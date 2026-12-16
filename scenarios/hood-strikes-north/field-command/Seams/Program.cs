using System;
using System.Reflection;
using GatesOfGeorgia.Field;
using UnityEngine;
const BindingFlags B=BindingFlags.Static|BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.DeclaredOnly;
var marks=typeof(Board).Assembly.GetType("GatesOfGeorgia.Field.MapMarks",true);
void Need(Type t,string n,Type r,params Type[] p){
 if(t.GetMethod(n,B,null,p,null)?.ReturnType!=r)throw new Exception(t.Name+"."+n);
 Console.WriteLine("PASS "+t.Name+"."+n);
}
Need(typeof(UnitGO),"Attack",typeof(void),typeof(UnitGO));
Need(typeof(ModStore),"Strain",typeof(int),typeof(int));
Need(marks,"Bar",typeof(void),typeof(UnitGO),typeof(Vector3),typeof(float),typeof(float),typeof(float),typeof(Color),typeof(int));
Need(marks,"Report",typeof(string),typeof(Unit),typeof(Formation));
Need(typeof(UIManager),"Update",typeof(void));
if(marks.GetField("settings",B)?.FieldType!=typeof(FieldSettings))throw new Exception("settings");
if(!typeof(GameModification).IsAssignableFrom(typeof(HoodFieldCommandMod))||typeof(HoodFieldCommandMod).GetConstructor(new[]{typeof(Mod)})==null)throw new Exception("loader");
Console.WriteLine("PASS Columbia settings and native mod loader contract");
