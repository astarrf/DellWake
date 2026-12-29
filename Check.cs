using System;
class Test {
 static int errors=0,tests=0;
 static Layout Normal(double rate) {return new Layout{Internal=1,Dell=1,Active=2,Other=0,Available=true,Hz=rate,Topology=4,PanelSource="1:1",DellSource="2:2"};}
 static Layout Down() {return new Layout{Internal=1,Dell=0,Active=1,Other=0,Available=true};}
 static void Check(string n,Layout l,Layout db,bool should) {
    tests++; bool ok=Layout.Match(l,db)==should; if(!ok)errors++; Console.WriteLine((ok?"PASS ":"FAIL ")+n);
 }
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
   Console.WriteLine("Total="+tests+" errors="+errors);return errors;
 }
}
