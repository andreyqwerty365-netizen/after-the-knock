using System;
using System.Reflection;
using AfterTheKnock;

public static class CircularPointerGestureTests
{
    static int checks, failures;
    static Type gestureType;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static object Start(double x,double y,double cx=0,double cy=0,double deadZone=10)
    {var gesture=Activator.CreateInstance(gestureType);gestureType.GetMethod("Begin").Invoke(gesture,new object[]{x,y,cx,cy,deadZone});return gesture;}
    static double Move(object gesture,double x,double y)=>(double)gestureType.GetMethod("Move").Invoke(gesture,new object[]{x,y});
    static double Arc(object gesture,double first,double last,double radius=40,double cx=0,double cy=0)
    {double result=0;int count=(int)Math.Ceiling(Math.Abs(last-first)/5);for(int i=1;i<=count;i++){double angle=(first+(last-first)*i/count)*Math.PI/180;result=Move(gesture,cx+Math.Cos(angle)*radius,cy+Math.Sin(angle)*radius);}return result;}
    public static int Main()
    {
        gestureType=typeof(Json).Assembly.GetType("AfterTheKnock.CircularPointerGesture");
        Check(gestureType!=null,"rotary controls have a shared circular pointer gesture");
        if(gestureType==null)return 1;
        var g=Start(40,0);Check(Math.Abs(Arc(g,0,720)-2)<.000001,"two full orbits retain complete turns across angle wrap");
        Check(Math.Abs(Arc(g,720,360)-1)<.000001,"reverse orbit subtracts rotation");
        g=Start(-40*Math.Cos(Math.PI/180),40*Math.Sin(Math.PI/180));
        Check(Math.Abs(Arc(g,179,181)-2d/360)<.000001,"crossing +180 is a small forward step");
        g=Start(-40*Math.Cos(Math.PI/180),-40*Math.Sin(Math.PI/180));
        Check(Math.Abs(Arc(g,-179,-181)+2d/360)<.000001,"crossing -180 is a small reverse step");
        g=Start(40,0);Check(Move(g,100,0)==0&&Move(g,20,0)==0,"radial horizontal movement cannot turn a control");
        Check(Move(g,-40,0)==0,"straight stroke through the hub cannot fake a half-turn");
        g=Start(1,1);Check(Move(g,-2,-2)==0&&Move(g,40,0)==0,"hub press waits until pointer leaves dead zone");
        Check(Math.Abs(Arc(g,0,90)-.25)<.000001,"hub press starts rotation at first real radius");
        Check(Math.Abs(Move(g,0,0)-.25)<.000001&&Math.Abs(Move(g,-40,0)-.25)<.000001,"crossing dead zone resets angle without a jump");
        Check(Math.Abs(Arc(g,180,270)-.5)<.000001,"rotation resumes smoothly after hub crossing");
        g=Start(140,200,100,200);Check(Math.Abs(Arc(g,0,360,40,100,200)-1)<.000001,"orbit uses projected control centre rather than screen origin");
        g=Start(40,0);Check(Move(g,double.NaN,0)==0&&Move(g,40,0)==0,"invalid pointer sample does not poison gesture");
        Console.WriteLine("CircularPointerGesture: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
