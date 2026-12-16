using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;

namespace GatesOfGeorgia.Field;

public sealed class SeamAudit
{
	public sealed class Requirement
	{
		public readonly string Owner;

		public readonly string Description;

		public readonly Func<bool> Check;

		public Requirement(string owner, string description, Func<bool> check)
		{
			Owner = owner;
			Description = description;
			Check = check;
		}
	}

	private readonly List<Requirement> wanted = new List<Requirement>();

	private readonly List<string> failures = new List<string>();

	private readonly List<string> armed = new List<string>();

	private readonly List<string> skipped = new List<string>();

	public int ArmedCount => armed.Count;

	public int SkippedCount => skipped.Count;

	public IList<string> Failures => failures;

	public void Method(string owner, Type type, string name, Type returns, params Type[] args)
	{
		string description = ((type == null) ? "?" : type.Name) + "." + name;
		wanted.Add(new Requirement(owner, description, delegate
		{
			if (type == null)
			{
				return false;
			}
			MethodInfo methodInfo = ((args == null || args.Length == 0) ? AccessTools.Method(type, name) : AccessTools.Method(type, name, args));
			return methodInfo != null && methodInfo.ReturnType == returns;
		}));
	}

	public void Field(string owner, Type type, string name, Type expected)
	{
		string description = ((type == null) ? "?" : type.Name) + "." + name;
		wanted.Add(new Requirement(owner, description, delegate
		{
			if (type == null)
			{
				return false;
			}
			FieldInfo fieldInfo = AccessTools.Field(type, name);
			return fieldInfo != null && (expected == null || fieldInfo.FieldType == expected);
		}));
	}

	public void Property(string owner, Type type, string name, Type expected)
	{
		string description = ((type == null) ? "?" : type.Name) + "::" + name;
		wanted.Add(new Requirement(owner, description, delegate
		{
			if (type == null)
			{
				return false;
			}
			PropertyInfo propertyInfo = AccessTools.Property(type, name);
			return propertyInfo != null && (expected == null || propertyInfo.PropertyType == expected);
		}));
	}

	public bool Holds(string owner)
	{
		bool result = true;
		for (int i = 0; i < wanted.Count; i++)
		{
			Requirement requirement = wanted[i];
			if (!(requirement.Owner != owner))
			{
				bool flag;
				try
				{
					flag = requirement.Check();
				}
				catch
				{
					flag = false;
				}
				if (!flag)
				{
					result = false;
					failures.Add(owner + ": " + requirement.Description);
				}
			}
		}
		return result;
	}

	public void Armed(string module)
	{
		armed.Add(module);
	}

	public void Skipped(string module, string why)
	{
		skipped.Add(module + " (" + why + ")");
	}

	public string Headline()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("Field Command: ");
		if (armed.Count == 0)
		{
			stringBuilder.Append("nothing armed");
		}
		else
		{
			stringBuilder.Append(armed.Count);
			stringBuilder.Append(" of ");
			stringBuilder.Append(armed.Count + skipped.Count);
			stringBuilder.Append(" rules armed");
		}
		if (skipped.Count != 0)
		{
			stringBuilder.Append(" - stock rules kept for ");
			for (int i = 0; i < skipped.Count; i++)
			{
				if (i > 0)
				{
					stringBuilder.Append(", ");
				}
				stringBuilder.Append(skipped[i]);
			}
		}
		stringBuilder.Append('.');
		return stringBuilder.ToString();
	}

	public string Report()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("seam audit. armed: ");
		stringBuilder.Append((armed.Count == 0) ? "none" : string.Join(", ", armed.ToArray()));
		stringBuilder.Append(". skipped: ");
		stringBuilder.Append((skipped.Count == 0) ? "none" : string.Join(", ", skipped.ToArray()));
		stringBuilder.Append('.');
		if (failures.Count != 0)
		{
			stringBuilder.Append(" missing seams: ");
			stringBuilder.Append(string.Join("; ", failures.ToArray()));
			stringBuilder.Append('.');
		}
		return stringBuilder.ToString();
	}
}
