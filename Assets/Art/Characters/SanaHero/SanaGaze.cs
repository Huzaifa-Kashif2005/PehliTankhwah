using UnityEngine;

// Eye axes follow the Blender mesh. Local -X faces forward and +Z points up.
[DisallowMultipleComponent, DefaultExecutionOrder(180)]
public sealed class SanaGaze : MonoBehaviour
{
    public Transform left, right;
    public SkinnedMeshRenderer face;
    public Transform focus;
    Quaternion neutralL, neutralR;
    int l, r;
    float blink, shift, scan, duration;
    Vector2 offset;
    readonly System.Random rng = new System.Random();
    float Range(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());

    void Awake()
    {
        neutralL=left.localRotation;
        neutralR=right.localRotation;
        l=face.sharedMesh.GetBlendShapeIndex("BlinkL");
        r=face.sharedMesh.GetBlendShapeIndex("BlinkR");
        blink=Time.time+Range(1.2f,2.7f);
        duration=.24f;
    }

    BilalGaze partner;
    void FindPartner()
    {
        scan=Time.time+1.5f;
        foreach(var candidate in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
        {
            if(candidate.name!="Skin_Bilal") continue;
            foreach(var bone in candidate.bones)
                if(bone && bone.name=="Head" && (bone.position-left.position).sqrMagnitude<36f)
                {
                    focus=bone; partner=bone.GetComponentInParent<BilalGaze>();
                    return;
                }
        }
    }

    float Lid(float t)
    {
        t/=duration;
        if(t<=0 || t>=1) return 0;
        return 100f*Mathf.SmoothStep(0,1,t<.37f?t/.37f:(1-t)/.51f);
    }

    void Aim(Transform eye, Quaternion rest)
    {
        var world=eye.parent.rotation*rest;
        var ray=Vector3.left;
        if(focus && focus.gameObject.activeInHierarchy)
        {
            var point=partner ? (partner.left.position+partner.right.position)*.5f : focus.position+Vector3.up*.078f;
            var direction=Quaternion.Inverse(world)*(point-eye.position);
            if(direction.x<-.3f)
                ray=Vector3.RotateTowards(ray,direction.normalized,21*Mathf.Deg2Rad,0);
        }
        ray=(ray+new Vector3(0,offset.x,offset.y)).normalized;
        var goal=rest*Quaternion.FromToRotation(Vector3.left,ray);
        eye.localRotation=Quaternion.Slerp(eye.localRotation,goal,1-Mathf.Exp(-28*Time.deltaTime));
    }

    void LateUpdate()
    {
        if(Time.deltaTime<=0) return;
        float now=Time.time;
        if(!focus && now>=scan && gameObject.scene.name!="W_Chase") FindPartner();
        if(now>=shift)
        {
            shift=now+Range(.44f,1.72f);
            offset=new Vector2(Range(-.017f,.017f),Range(-.012f,.012f));
        }
        Aim(left,neutralL);
        Aim(right,neutralR);
        face.SetBlendShapeWeight(l,Lid(now-blink));
        face.SetBlendShapeWeight(r,Lid(now-blink-.007f));
        if(now>blink+duration+.01f)
        {
            blink=now+(rng.NextDouble()<.09? .13f:Range(2.1f,5.1f));
            duration=Range(.205f,.29f);
        }
    }
}
