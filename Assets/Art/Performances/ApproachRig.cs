using UnityEngine;
using PehliTankhwah;
using System;

// Distance driven, so the existing scene events, timing and arrival marks stay intact.
internal sealed class ApproachRig
{
    readonly Transform root, pelvis;
    readonly Vector3 origin, axis, right, rest;
    readonly Quaternion rotation;
    readonly float length, stride;
    readonly int count, first;
    readonly Leg[] legs;
    readonly Transform armL, armR;
    readonly bool lead;
    public float PlantError { get; private set; }

    sealed class Leg
    {
        readonly Transform thigh, shin, ankle;
        readonly Quaternion a,b,c,level;
        readonly Vector3 start;
        readonly float upper,lower;
        public Leg(Func<string,Transform> bone,string side)
        {
            thigh=bone(side+"_UpperLeg"); shin=bone(side+"_LowerLeg"); ankle=bone(side+"_Foot");
            a=thigh.localRotation;b=shin.localRotation;c=ankle.localRotation;
            upper=Vector3.Distance(thigh.position,shin.position);
            lower=Vector3.Distance(shin.position,ankle.position);
            start=ankle.position; level=ankle.rotation;
        }
        public void Reset(){thigh.localRotation=a;shin.localRotation=b;ankle.localRotation=c;}
        public float Solve(Vector3 offset,Vector3 forward,Vector3 lateral,float roll)
        {
            var target=start+offset;
            var ray=target-thigh.position;
            float d=Mathf.Clamp(ray.magnitude,Mathf.Abs(upper-lower)+.0001f,upper+lower-.0001f);
            var dir=ray.normalized;
            var pole=Vector3.ProjectOnPlane(forward+lateral*.09f,dir).normalized;
            float reach=(upper*upper-lower*lower+d*d)/(2*d);
            var knee=thigh.position+dir*reach+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-reach*reach));
            thigh.rotation=Quaternion.FromToRotation(shin.position-thigh.position,knee-thigh.position)*thigh.rotation;
            shin.rotation=Quaternion.FromToRotation(ankle.position-shin.position,target-shin.position)*shin.rotation;
            ankle.rotation=Quaternion.AngleAxis(roll,Vector3.Cross(Vector3.up,forward))*level;
            return Vector3.Distance(target,ankle.position);
        }
    }

    public ApproachRig(SimpleMove move,Func<string,Transform> bone)
    {
        root=move.transform;origin=root.position;
        var travel=root.rotation*move.offset;
        axis=travel.normalized;right=Vector3.Cross(Vector3.up,axis).normalized;
        lead=root.name=="Robber_2";first=lead?1:0;
        length=travel.magnitude;
        count=lead?8:7;stride=length/count;
        pelvis=bone("Hips");rest=pelvis.localPosition;rotation=pelvis.localRotation;
        legs=new[]{new Leg(bone,"Left"),new Leg(bone,"Right")};
        armL=bone("Left_UpperArm");armR=bone("Right_UpperArm");
    }

    public void Reset()
    {
        pelvis.localPosition=rest;pelvis.localRotation=rotation;
        foreach(var leg in legs)leg.Reset();
    }
    public void Apply()
    {
        Reset();
        float distance=Mathf.Clamp(Vector3.Dot(root.position-origin,axis),0,length);
        if(distance<.00001f||distance>=length-.00001f)return;
        float cycle=distance/stride;
        int step=Mathf.Min(count-1,Mathf.FloorToInt(cycle)),swing=(step+first)%2;
        float t=cycle-step, mix=Mathf.SmoothStep(0,1,t);
        float weight=Mathf.SmoothStep(0,1,Mathf.Min(cycle,count-cycle));
        float lift=Mathf.Sin(Mathf.PI*t);
        float sign=swing==0?1:-1;
        float shift=sign*lift*weight;
        float twist=sign*(1-2*mix)*weight;
        pelvis.position+=axis*(-.069f*weight)+right*(shift*.039f)-Vector3.up*(weight*(.063f-.032f*lift*lift));
        pelvis.rotation=Quaternion.AngleAxis(-5*twist,Vector3.up)*Quaternion.AngleAxis(2*shift,axis)*pelvis.rotation;
        for(int i=0;i<2;i++)
        {
            bool moving=i==swing;
            float mark(int k)=>k<=0?0:k>=count-1?length:(k+.5f)*stride;
            float landing=moving?Mathf.Lerp(mark(step-1),mark(step+1),mix):mark(step);
            float narrow=moving?Mathf.Lerp(step<=1?0:1,step>=count-2?0:1,mix):(step==0||step==count-1?0:1);
            var outwards=right*(i==0?-1:1);
            var offset=axis*landing-outwards*(narrow*.068f);
            if(moving)offset+=Vector3.up*(.092f*lift*lift);
            float error=legs[i].Solve(offset,axis,outwards,moving?lift*lift*(12-20*t):0);
            if(!moving)PlantError=Mathf.Max(PlantError,error);
        }
        armL.rotation=Quaternion.AngleAxis(14*twist,right)*armL.rotation;
        armR.rotation=Quaternion.AngleAxis(-14*twist,right)*armR.rotation;
    }
}
