using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Forms;
using D=System.Collections.Generic.Dictionary<string,object>;
partial class Studio {
 void testRC20(){
  var rows=new List<string>();
  Action<bool,string> ok=(v,key)=>rows.Add((v?"PASS ":"FAIL ")+key);
  try{
   previewing=true;
   Directory.CreateDirectory(dir);
   string portable=Path.Combine(dir,"便携 版"),folder=Path.Combine(portable,"ComfyUI");
   string exe=Path.Combine(portable,@"python_embeded\python.exe");
   foreach(var sub in new[]{"comfy","models"})Directory.CreateDirectory(Path.Combine(folder,sub));
   Directory.CreateDirectory(Path.GetDirectoryName(exe));
   foreach(var file in new[]{exe,Path.Combine(folder,"main.py"),Path.Combine(folder,@"comfy\sd.py")})File.WriteAllText(file,"");
   var guess=guess20(portable);
   ok(guess[0]==folder&&guess[1]==folder&&guess[2]==exe,"portable data and interpreter");
   var cfg20=validatedDevice20(folder,folder,exe,"auto");
   write10(preferences20,cfg20);set20(J().Deserialize<D>(File.ReadAllText(preferences20)));
   ok(home==folder&&code20==folder&&root==Path.Combine(home,@"models\loras"),"persist data folder");
   totalGpu20=8192;
   ok(compact20&&size20(0)==5&&size20(4)==6&&size20(2)==2,"8 GiB defaults");
   ok(parametersRC10()[1]=="1280 × 720","fresh 16 by 9 size");
   var info20=new ProcessStartInfo(python20){UseShellExecute=false};
   process20(info20);
   ok(info20.EnvironmentVariables["HUIJING_PROFILE20"]=="compact"&&info20.EnvironmentVariables["HUIJING_BASE20"]==home&&info20.EnvironmentVariables["HUIJING_CODE20"]==folder,"child settings");
   string saved=J().Serialize(new[]{waiRC10,"1536 × 864","0","3","22","4.8","32","1234"});
   syncRC10(saved);ok(parametersRC10().SequenceEqual(J().Deserialize<string[]>(saved)),"retain custom preset");
   totalGpu20=16384;ok(!compact20&&size20(0)==0,"16 GiB standard");
   restore10="";
   ok(parametersRC10()[1]=="1536 × 864","primary 16 GiB wide default");
   totalGpu20=12288;
   ok(!compact20&&parametersRC10()[1]=="1536 × 864"&&size20(4)==4,"primary 12 GiB wide and tall defaults");
   var start21=new ProcessStartInfo(python20){UseShellExecute=false};
   process20(start21);
   ok(start21.EnvironmentVariables["HUIJING_PROFILE20"]=="standard","primary child profile");
   syncRC10(J().Serialize(new[]{waiRC10,"1280 × 720","0","1","30","4","23","8765"}));
   ok(parametersRC10()[1]=="1280 × 720"&&parametersRC10()[7]=="8765","primary retains a smaller saved preset");
   role="character_token, silver hair, blue eyes, silver hair";protectedWords="character_token, silver hair";locked83="silver hair";
   var evidence21=split(roleEvidence21());
   ok(evidence21.Count(v=>v=="silver hair")==1&&evidence21.Contains("blue eyes")&&!evidence21.Contains("character_token"),"shared locked identity evidence");
   policy20="compact";ok(compact20,"manual compact");
   policy20="standard";totalGpu20=8192;ok(!compact20,"manual standard");
   bool invalid=false;
   try{validatedDevice20(home,home,Path.Combine(folder,"missing.exe"),policy20);}catch(InvalidDataException){invalid=true;}
   ok(invalid,"missing interpreter is rejected");
   string venv=Path.Combine(folder,@".venv\Scripts\python.exe");
   Directory.CreateDirectory(Path.GetDirectoryName(venv));File.WriteAllText(venv,"");
   ok(recommendedPy20(folder)==venv,"prefer local .venv");
   using(var s=typeof(Studio).Assembly.GetManifestResourceStream("runtime20"))ok(s!=null&&s.Length>1000,"embedded device runtime");
   using(var timer20=new Timer{Interval=180}){
    timer20.Tick+=(sender,e)=>{
     var form20=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Text.Contains("设备与路径"));
     if(form20==null)return;
     timer20.Stop();
     ok(walk18(form20).OfType<Button>().Any(b=>b.Text=="检测环境")&&walk18(form20).OfType<TextBox>().Count(x=>!x.ReadOnly)==3,"device dialog controls");
     form20.Close();
    };
    timer20.Start();devices20(this);
   }
  }catch(Exception e){rows.Add("FAIL "+e);}
  File.WriteAllLines("testRC20.log",rows);Environment.ExitCode=rows.Any(k=>k.StartsWith("FAIL"))?1:0;
 }
}
