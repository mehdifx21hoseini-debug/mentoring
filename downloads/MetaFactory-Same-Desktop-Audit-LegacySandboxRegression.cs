using System;using System.IO;using System.Linq;using System.Reflection;using System.Collections.Generic;using System.Web.Script.Serialization;
class LegacySandboxRegression
{
 static int checks;static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static int Main(string[] args)
 {
  string temp=Path.Combine(Path.GetTempPath(),"mf-old-new-policy-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
  try
  {
   var assembly=Assembly.LoadFrom(args[0]);var sandbox=assembly.GetType("MTManager.SandboxLaunch",true);var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
   int native=(int)sandbox.GetField("NativeBudget",flags).GetRawConstantValue(),perBox=(int)sandbox.GetField("BoxBudget",flags).GetRawConstantValue();Check(native==28,"native MT4 routing budget28");Check(perBox==24,"group capacity24");
   var type=sandbox.GetNestedType("Assignments",BindingFlags.NonPublic);object map=Activator.CreateInstance(type,flags,null,new object[]{temp},null);var assign=type.GetMethod("Assign",flags);
   var names=new List<string>();for(int i=0;i<200;i++)names.Add((string)assign.Invoke(map,new object[]{Path.Combine(temp,"MT4-"+i)}));
   var groups=names.GroupBy(x=>x).ToArray();Check(groups.Length==9,"200overflow assignments create9groups");Check(groups.All(x=>x.Count()<=24),"every group bounded without total count cutoff");Check(names.All(x=>x.StartsWith("MetaFactory_")),"only owned dedicated group names");Check(!names.Contains("DefaultBox"),"never default box");
   Check(names[0]==(string)assign.Invoke(map,new object[]{Path.Combine(temp,"MT4-0")}),"samecopy assignment stable");
   string path=Path.Combine(temp,"map.tsv");type.GetMethod("Save",flags).Invoke(map,new object[]{path});object restored=type.GetMethod("Read",flags).Invoke(null,new object[]{path,temp});
   var boxes=(Dictionary<string,string>)type.GetField("Boxes",flags).GetValue(restored);Check(boxes.Count==200,"all200assignments survive persistence");Check(names[199]==(string)assign.Invoke(restored,new object[]{Path.Combine(temp,"MT4-199")}),"lastgroup assignment stable afterread");
   var expected=sandbox.GetMethod("ExpectedTerminal",flags);var before=new HashSet<int>{12};string exe=Path.Combine(temp,"MT4-0","terminal.exe");string box=names[0];
   Func<int,string,ulong,string,bool> match=(pid,actualBox,created,image)=>(bool)expected.Invoke(null,new object[]{box,exe,(ulong)100,before,pid,actualBox,created,image});
   Check(match(15,box,110,exe),"fresh exact executable/box matches");Check(!match(12,box,110,exe),"preexisting PID rejected");Check(!match(15,"DefaultBox",110,exe),"wrong box rejected");Check(!match(15,box,99,exe),"old creation time rejected");Check(!match(15,box,110,null),"unknown executable rejected");Check(!match(15,box,110,Path.Combine(temp,"Start.exe")),"helper launcher not accepted as terminal");
   Console.WriteLine(new JavaScriptSerializer().Serialize(new{assembly_version=assembly.GetName().Version.ToString(),checks_passed=checks,checks_failed=0,overflow_assignments=200,managed_groups=groups.Length,max_group_size=groups.Max(x=>x.Count()),scope="Pure assignment/persistence/PID-identity regression inMono/Linux. No Windows, Sandboxie driver, broker, GUI capacity or live-terminal validation."}));return 0;
  }
  catch(Exception error){Console.Error.WriteLine(error);return 1;}
  finally{try{Directory.Delete(temp,true);}catch{}}
 }
}
