using System;

namespace AfterTheKnock
{
    // Screen-space orbit, independent of frame rate, control size and Unity's input backend.
    public sealed class CircularPointerGesture
    {
        double centerX,centerY,minimumRadius,lastX,lastY,turns;
        bool hasAngle;
        public void Begin(double x,double y,double cx,double cy,double deadZone)
        {
            centerX=cx;centerY=cy;minimumRadius=Math.Max(1,deadZone);turns=0;hasAngle=false;
            Move(x,y);
        }
        public double Move(double x,double y)
        {
            if(double.IsNaN(x)||double.IsInfinity(x)||double.IsNaN(y)||double.IsInfinity(y)){hasAngle=false;return turns;}
            x-=centerX;y-=centerY;
            if(x*x+y*y<minimumRadius*minimumRadius){hasAngle=false;return turns;}
            if(hasAngle)
            {
                // A straight drag through the hub is radial movement, not a 180-degree orbit.
                double dx=x-lastX,dy=y-lastY,length=dx*dx+dy*dy;
                double t=length>0?Math.Max(0,Math.Min(1,-(lastX*dx+lastY*dy)/length)):0;
                double nearX=lastX+t*dx,nearY=lastY+t*dy;
                if(nearX*nearX+nearY*nearY>=minimumRadius*minimumRadius)
                    turns+=Math.Atan2(lastX*y-lastY*x,lastX*x+lastY*y)/(2*Math.PI);
            }
            lastX=x;lastY=y;hasAngle=true;return turns;
        }
    }
}
