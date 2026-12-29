using System;
class Test {
 static int errors=0,tests=0;
 static Layout Normal(double rate) {return new Layout{Internal=1,Dell=1,Active=2,Other=0,Available=true,Hz=rate,Topology=4,PanelSource="1:1",DellSource="2:2"};}
 static Layout Down() {return new Layout{Internal=1,Dell=0,Active=1,Other=0,Available=true};}
 static void Check(string n,Layout l,Layout db,bool should) {
    tests++; bool ok=Layout.Match(l,db)==should; if(!ok)errors++; Console.WriteLine((ok?"PASS ":"FAIL ")+n);
 }
 static void Assert(string n,bool ok){tests++;if(!ok)errors++;Console.WriteLine((ok?"PASS ":"FAIL ")+n);}
 static int Main(){
   Check("lost 120",Down(),Normal(120),true);
   Check("lost 119.88",Down(),Normal(119.88),true);
   Check("healthy 120",Normal(120),Normal(120),false);
   Check("healthy 60",Normal(60),Normal(60),false);
   Check("lost 60",Down(),Normal(60),false);
   Layout x=Down();x.Available=false;Check("unplugged",x,Normal(120),false);
   x=Down();x.Other=1;Check("extra monitor",x,Normal(120),false);
   x=Normal(120);x.Topology=1;Check("manual internal",Down(),x,false);
   x=Normal(120);x.Topology=2;Check("cloned",Down(),x,false);
   x=Down();x.Error=5;Check("no permission",x,Normal(120),false);
   x=Normal(120);x.Error=122;Check("unstable",Down(),x,false);
   x=Down();x.Internal=0;Check("no panel",x,Normal(120),false);
   x=Normal(120);x.Other=1;Check("complex saved",Down(),x,false);
   x=Normal(120);x.DellSource=x.PanelSource;Check("same source",Down(),x,false);
   Layout clone=Normal(60);clone.Topology=2;clone.DellSource=clone.PanelSource;
   Layout high=Normal(120), err=new Layout{Error=122}, absent=Down(); absent.Available=false;
   Adaptive a=new Adaptive();
   Assert("unlock delay",Adaptive.FirstCheckDelay(2600)==0 && Adaptive.FirstCheckDelay(200)==850);
   a.Begin(false); a.Cloning(0);
   Assert("first frame",a.Clone(0,clone,clone)==Adaptive.Step.Wait);
   Assert("brief signal",a.Clone(390,clone,clone)==Adaptive.Step.Wait);
   Assert("unstable",a.Clone(540,err,clone)==Adaptive.Step.Wait);
   Assert("resets dwell",a.Clone(790,clone,clone)==Adaptive.Step.Wait && a.Clone(1050,clone,clone)==Adaptive.Step.Wait);
   Assert("stable",a.Clone(1500,clone,clone)==Adaptive.Step.Extend);
   a.Restoring(1800);
   Assert("live extended DB delayed",a.Verify(1980,high,clone)==Adaptive.Step.Wait && a.Verify(4300,high,clone)==Adaptive.Step.Wait && a.Verify(7000,high,clone)==Adaptive.Step.Done);
   a.Begin(false);a.Cloning(0);
   Assert("lost clone timer",a.Clone(6000,err,err)==Adaptive.Step.Wait && a.Clone(6500,err,err)==Adaptive.Step.Extend);
   Assert("extension already active",a.Clone(9000,high,high)==Adaptive.Step.Done);
   a.Restoring(0); a.Verify(500,Down(),high);a.Verify(1100,Down(),high);
   Assert("retry once",a.Verify(2400,Down(),high)==Adaptive.Step.RecoverSlow);
   a.Cloning(2500);
   Assert("backup dwell",a.HoldMs==3650 && a.Rounds==2);
   a.Restoring(0);a.Verify(500,Down(),high);a.Verify(1300,Down(),high);
   Assert("no third clone",a.Verify(2500,Down(),high)==Adaptive.Step.Wait && a.Verify(5500,Down(),high)==Adaptive.Step.Stop);
   a.Begin(false);a.Cloning(0);a.Restoring(0);a.Verify(100,clone,clone);a.Verify(1000,clone,clone);
   Assert("restore retry",a.Verify(2500,clone,clone)==Adaptive.Step.Extend);
   a.Restoring(0);a.Verify(100,clone,clone);a.Verify(1200,clone,clone);
   Assert("back to internal only on persistent clone",a.Verify(5000,clone,clone)==Adaptive.Step.Internal);
   a.Begin(true);a.Cloning(0);Assert("long setting",a.HoldMs==3650);
   x=Normal(60);x.Other=1;Assert("new external",a.Clone(300,x,clone)==Adaptive.Step.Stop);
   a.Restoring(0);Assert("removed",a.Verify(6000,absent,high)==Adaptive.Step.Stop);
   a.Restoring(0);a.Verify(0,high,high);a.Verify(460,high,high);Assert("normal extension",a.Verify(1400,high,high)==Adaptive.Step.Done);
   Console.WriteLine("Total="+tests+" errors="+errors);return errors;
 }
}
