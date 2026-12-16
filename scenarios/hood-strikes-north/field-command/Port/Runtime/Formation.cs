namespace GatesOfGeorgia.Field;

public sealed class Formation
{
	public readonly string Key;

	public readonly string Side;

	public readonly string Parent;

	public readonly FieldRole Role;

	public bool IsCommand
	{
		get
		{
			if (Role != FieldRole.Army)
			{
				return Role == FieldRole.Corps;
			}
			return true;
		}
	}

	public Formation(string key, string side, string parent, FieldRole role)
	{
		Key = key;
		Side = side;
		Parent = parent;
		Role = role;
	}
}
