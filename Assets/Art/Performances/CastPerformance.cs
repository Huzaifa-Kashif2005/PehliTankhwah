using System;
using System.Collections.Generic;
using UnityEngine;
using PehliTankhwah;

// Additive acting on the authored scene pose. Runs before the independent blink and eye controllers.
[DefaultExecutionOrder(145), DisallowMultipleComponent]
public sealed class CastPerformance : MonoBehaviour
{
    public SkinnedMeshRenderer face;
    public Transform eye;
    public string actor;
    public string Cue {get; private set;}
    public bool Speaking {get; private set;}
    public float Mouth {get; private set;}
    ApproachRig approach;
    Animator animator;   // when an Animator drives the body, act on top of its pose instead of the stored scene pose
    public float FootError => approach?.PlantError ?? 0;
    Transform head,neck,chest,upper,lower,hand,otherUpper,otherLower,otherHand;
    Transform[] joints;
    Quaternion[] rest;
    Vector3 front,side,up;
    AudioSource[] channels;
    AudioSource voice;
    AudioClip last;
    int[] shapes;
    float phase,age,smile,worry,brow,squint,press,purse,tilt,nod,turn,gesture,lean;
    bool riding,waiting,office,lane,robber,passenger,driver;
    static readonly string[] names={"Smile_L","Smile_R","Concern","BrowRaise_L","BrowRaise_R","Squint_L","Squint_R","LipPress","JawLower","Pucker","LipCornerDown_L","LipCornerDown_R","UpperLipLift","LowerLipDrop"};

    // Build one 50 Hz amplitude curve per take. Silent guide files use the authored rhythm.
    static readonly Dictionary<AudioClip,float[]> curves = new Dictionary<AudioClip,float[]>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => curves.Clear();
    static float[] Envelope(AudioClip clip)
    {
        if(curves.TryGetValue(clip,out var result)) return result;
        if(clip.loadType!=AudioClipLoadType.DecompressOnLoad) return curves[clip]=null;
        var data=new float[clip.samples*clip.channels];
        if(!clip.GetData(data,0))return curves[clip]=null;
        int stride=Math.Max(1,clip.frequency/50)*clip.channels;
        var bins=new float[(data.Length+stride-1)/stride];
        float peak=0;
        for(int i=0;i<data.Length;i++)bins[i/stride]+=data[i]*data[i];
        for(int i=0;i<bins.Length;i++)peak=Mathf.Max(peak,bins[i]=Mathf.Sqrt(bins[i]/stride));
        if(peak<.0001f)return curves[clip]=null;
        for(int i=0;i<bins.Length;i++)bins[i]=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.028f,.64f,bins[i]/peak));
        return curves[clip]=bins;
    }

    Transform Bone(string id)=>Array.Find(face.bones,b=>b&&b.name==id);
    void Start()
    {
        head=Bone("Head");neck=Bone("Neck");chest=Bone("UpperChest");
        upper=Bone("Right_UpperArm");lower=Bone("Right_LowerArm");hand=Bone("Right_Hand");
        otherUpper=Bone("Left_UpperArm");otherLower=Bone("Left_LowerArm");otherHand=Bone("Left_Hand");
        joints=new[]{head,neck,chest,upper,lower,hand,otherUpper,otherLower,otherHand};
        if(!eye||Array.Exists(joints,b=>!b)){enabled=false;return;}
        rest=Array.ConvertAll(joints,b=>b.localRotation);
        animator=GetComponentInChildren<Animator>();
        shapes=Array.ConvertAll(names,n=>face.sharedMesh.GetBlendShapeIndex(n));
        var scene=gameObject.scene.name;
        riding=scene=="W_Chase"||scene=="C_Morning"&&actor=="Bilal";
        office=scene=="W_Office";waiting=scene=="C_Waiting";lane=scene=="C_Choice";
        robber=actor=="Robber";
        passenger=robber&&riding&&transform.localPosition.z<-.2f;
        driver=robber&&(riding?!passenger:transform.root.name=="Robber_1");
        if(robber && lane && GetComponentInParent<SimpleMove>() is SimpleMove route)
            approach=new ApproachRig(route,Bone);
        phase=(Mathf.Abs(GetEntityId().GetHashCode()%971)/971f)*6.28f;
        // The eye mesh has -X forward, +Z up. Cache axes before gaze changes.
        front=transform.InverseTransformDirection(eye.TransformDirection(Vector3.left));
        up=transform.InverseTransformDirection(eye.TransformDirection(Vector3.forward));
        side=Vector3.Cross(up,front).normalized;
        channels=GameAudio.I.GetComponents<AudioSource>();
    }

    void Restore(){
        approach?.Reset();
        if(rest==null)return;
        for(int i=0;i<rest.Length;i++)if(joints[i])joints[i].localRotation=rest[i];
    }
    void OnDisable(){
        Restore();
        if(face&&shapes!=null)foreach(int i in shapes)if(i>=0)face.SetBlendShapeWeight(i,0);
    }
    static float Beat(float u,float at,float span){
        float k=Mathf.Clamp01(1-Mathf.Abs(u-at)/span);
        return k*k*(3-2*k);
    }
    static void Swing(Transform a,Transform b,Vector3 toward,float amount){
        var axis=Vector3.Cross(b.position-a.position,toward);
        if(axis.sqrMagnitude>.00001f)a.rotation=Quaternion.AngleAxis(amount,axis.normalized)*a.rotation;
    }
    void Pose(int i,float value){if(shapes[i]>=0)face.SetBlendShapeWeight(shapes[i],Mathf.Clamp(value,0,100));}
    void LateUpdate()
    {
        if(rest==null||Time.deltaTime<=0)return;
        if(!(animator&&animator.isActiveAndEnabled&&animator.runtimeAnimatorController))Restore();
        float dt=Time.deltaTime;age+=dt;
        if(!voice)foreach(var src in channels)if(src&&src.clip&&src.clip.name.StartsWith("VO_",StringComparison.Ordinal)){voice=src;break;}
        var clip=voice&&voice.isPlaying?voice.clip:null;
        if(last!=clip){last=clip;Cue=clip?clip.name.Substring(3):"";}
        Speaking=clip&&!driver&&Dialogue.Lines.TryGetValue(Cue??"",out var line)&&line.Speaker==actor;
        float sec=clip?voice.time:0,u=clip?sec/Mathf.Max(.01f,clip.length):0;
        float env=clip?Mathf.Clamp01(Mathf.Min(sec/.16f,(clip.length-sec)/.24f)):0;
        float beat=Beat(u,.24f,.16f)+.74f*Beat(u,.72f,.16f);
        float breath=Mathf.Sin(age*(lane?2.9f:waiting?1.22f:1.65f)+phase);
        float drift=Mathf.Sin(age*.94f+phase);
        float s=0,w=lane?(robber?12:42):0,b=0,q=robber?23:0,p=0;
        float pitch=0,yaw=0,roll=0,arm=0,bend=0;
        if(waiting){
            float sink=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.4f,7.6f,age));
            yaw=11*Beat(age,2.3f,1.8f)-6*sink;pitch=13*sink-3*Beat(age,2,1);
            w=23+53*sink;b=19*Beat(age,2,1.5f);p=36*sink;roll=-4*sink;bend=3*sink;
        }
        if(Speaking){
            switch(Cue){
                case "Home_01":s=32;b=39;roll=-6;pitch=-3;break;
                case "Home_02":s=54;b=27;pitch=5*beat;arm=11*beat;break;
                case "Home_03":s=25;b=29;pitch=6*beat;arm=15*beat;break;
                case "Home_04":s=64;b=26;arm=22*beat;pitch=5*beat-2;roll=3;break;
                case "Home_05":s=22*(1-u);w=53*u;roll=-5;pitch=4*u;arm=7;break;
                case "Home_06":s=77;q=46;pitch=-6+3*Mathf.Sin(sec*15);bend=2*Mathf.Sin(sec*15);break;
                case "Office_01":pitch=8*Beat(u,.32f,.26f);s=19*u;b=15;arm=7*beat;break;
                case "Office_02":pitch=11*beat;w=29;s=24;arm=8;break;
                case "Office_03":w=32;q=20;pitch=4*beat;arm=10*beat;bend=2;break;
                case "Bike_01":s=71;b=32;roll=-4;break;
                case "Ride_01":w=49;yaw=-8*beat;break;
                case "Ride_02":yaw=12;pitch=-4;q=40;break;
                case "Ride_03":w=27;s=36;q=19;pitch=5*beat;break;
                case "Lane_01":q=45;pitch=6*beat;arm=25*beat;bend=4;break;
                case "Lane_02":w=72;b=32;pitch=-5+4*beat;arm=32;bend=4;break;
                case "Refuse_01":w=46;q=36;yaw=7*Mathf.Sin(u*12)*Beat(u,.28f,.3f);pitch=-4;break;
                case "Give_01":w=86;b=26;pitch=12-17*u;roll=-5;arm=37*beat;bend=6;break;
                case "Give_02":w=54;q=35;yaw=13*Beat(u,.74f,.18f);arm=27*beat;break;
            }
            s*=env;b*=env;arm*=env;pitch*=env;yaw*=env;roll*=env;bend*=env;
        }else if(clip){
            if(Cue=="Home_04"||Cue=="Home_01"||Cue=="Bike_02")s=33*env;
            if(Cue=="Home_05"||Cue=="Office_03")w=30*env;
            if(Cue=="Office_01"||Cue=="Home_03")pitch=6*Beat(u,.76f,.17f);
            if(lane&&!robber){w=64;pitch=-3;b=21;}
            if(driver&&lane)yaw=16*Beat(u,.45f,.36f);
        }
        float jaw=0,round=0;
        if(Speaking&&!robber){
            var audio=Envelope(clip);
            float pulse=audio!=null?audio[Mathf.Min(audio.Length-1,(int)(sec*50))]:
                (.5f+.45f*Mathf.Sin(sec*25+Mathf.Sin(sec*9)))*(1-Beat(u,.51f,.063f));
            jaw=env*pulse*(Cue=="Give_01"?78:54);round=jaw*(.32f+.28f*Mathf.Cos(sec*12));
            p=env*14*(1-pulse);
        }
        float f=1-Mathf.Exp(-7*dt),fast=1-Mathf.Exp(-22*dt);
        smile=Mathf.Lerp(smile,s,f);worry=Mathf.Lerp(worry,w,f);brow=Mathf.Lerp(brow,b,f);
        squint=Mathf.Lerp(squint,q,f);press=Mathf.Lerp(press,p,fast);purse=Mathf.Lerp(purse,round,fast);
        Mouth=Mathf.Lerp(Mouth,jaw,fast);
        Pose(0,smile);Pose(1,smile*.89f);Pose(2,worry);Pose(3,brow);Pose(4,brow*.72f);
        Pose(5,squint);Pose(6,squint);Pose(7,press);Pose(8,Mouth);Pose(9,purse);
        tilt=Mathf.Lerp(tilt,roll,f);nod=Mathf.Lerp(nod,pitch,f);turn=Mathf.Lerp(turn,yaw,f);
        gesture=Mathf.Lerp(gesture,arm,f);lean=Mathf.Lerp(lean,bend,f);
        Pose(10,worry*.48f);Pose(11,worry*.41f);
        Pose(12,Mouth*.35f);Pose(13,Mouth*.52f);
        approach?.Apply();
        var F=transform.TransformDirection(front);var U=transform.TransformDirection(up);var X=transform.TransformDirection(side);
        if(!riding)chest.rotation=Quaternion.AngleAxis(lean-.66f*breath,X)*chest.rotation;
        neck.rotation=Quaternion.AngleAxis(.31f*nod+.55f*breath,X)*neck.rotation;
        head.rotation=Quaternion.AngleAxis(turn+1.25f*drift,U)*Quaternion.AngleAxis(.69f*nod,X)*Quaternion.AngleAxis(tilt+.6f*drift,F)*head.rotation;
        if(!riding&&!waiting){
            Swing(upper,lower,F,gesture*.5f);
            Swing(lower,hand,F+U*.55f,gesture);
            hand.rotation=Quaternion.AngleAxis(gesture*.38f,F)*hand.rotation;
            if(lane&&!robber){
                Swing(otherUpper,otherLower,F,gesture*.42f);
                Swing(otherLower,otherHand,F+U*.55f,gesture*.91f);
            }
        }
    }
}
