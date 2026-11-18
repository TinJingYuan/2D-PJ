using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Scene-authored work configuration; session progress lives in the existing LaborDayProgress.
public sealed class CultivationWorkSite : MonoBehaviour
{
    [Serializable] public class Point { public Transform anchor; public GameObject before, after; }
    public Point[] clearing=new Point[4], tilling=new Point[6], sowing=new Point[6];
    public Transform soldier;
    public Transform[] patrolWaypoints;
    public CultivationPresentation presentation;
    public TMP_Text prompt;
    public Image holdFill;
    public GameObject holdBar;
    public float interactionRadius=.85f, tillSeconds=1.5f, patrolSpeed=1.5f;
    int held=-1; float elapsed; bool patrolling, feedbackActive;
    Transform animated;
    Vector3 savedPosition, savedScale;
    Quaternion savedRotation;
    public bool FeedbackActive => feedbackActive;
    public float HoldProgress => tillSeconds > 0 ? Mathf.Clamp01(elapsed / tillSeconds) : 0;
    void Prompt(TMP_Text label, string text, Vector3 point)
    {
        if (presentation != null) presentation.PromptAt(text, point);
        else label.text = text;
    }
    void Hide(TMP_Text label)
    {
        if (presentation != null) presentation.HidePrompt();
        else label.text = "";
    }
    public string Objective => LaborDayProgress.Count<4 ? $"清理荒地（{LaborDayProgress.Count}/4）" : !LaborDayProgress.ResidentHeard ? "聽居民說話" : LaborDayProgress.Total(LaborDayProgress.Tilled)<6 ? $"翻土作業（{LaborDayProgress.Total(LaborDayProgress.Tilled)}/6）" : LaborDayProgress.Total(LaborDayProgress.Sown)<6 ? $"播種作業（{LaborDayProgress.Total(LaborDayProgress.Sown)}/6）" : "工作完成\n向帶隊居民回報，再前往配給處領取糧食。";
    void OnEnable(){Refresh();}
    public void Refresh(){Apply(clearing,LaborDayProgress.Cleared);Apply(tilling,LaborDayProgress.Tilled);Apply(sowing,LaborDayProgress.Sown);
        bool sowingUnlocked = LaborDayProgress.Total(LaborDayProgress.Tilled)==6 && LaborDayProgress.PatrolHeard;
        for(int i=0;i<sowing.Length;i++)if(sowing[i].before!=null)sowing[i].before.SetActive(sowingUnlocked && !LaborDayProgress.Sown[i]);
        Cancel();}
    static void Apply(Point[] points,bool[] flags){for(int i=0;i<points.Length;i++){if(points[i]==null)continue;if(points[i].before!=null)points[i].before.SetActive(!flags[i]);if(points[i].after!=null)points[i].after.SetActive(flags[i]);}}
    void Cancel(){held=-1;elapsed=0;if(holdBar!=null)holdBar.SetActive(false);}
    public bool Handle(LaborDayController controller,PlayerMovement player,TMP_Text label,float dt)
    {
        if(!LaborDayProgress.Briefed || LaborDayProgress.Reported)return false;
        if (feedbackActive || (presentation != null && presentation.ShowingStageCompletion)) { Hide(label); return true; }
        if(LaborDayProgress.Count==4 && !LaborDayProgress.ResidentHeard){Cancel();controller.Talk("居民",controller.fieldResidentPortrait,new[]{"我們才剛到這裡，就得先替自己搭住處。","昨天還在找木料，今天又要把這片荒地整好。","大家都說，等家園建起來，日子就能安定了。","可是種子什麼時候能收成，誰也說不準。","先把眼前的活做好吧。希望家人今晚能吃飽。"},()=>{LaborDayProgress.ResidentHeard=true;StoryProgress.Save();});return true;}
        if(LaborDayProgress.Total(LaborDayProgress.Tilled)>=3 && !LaborDayProgress.PatrolHeard){Cancel();if(!patrolling)StartCoroutine(Patrol(controller));Hide(label);return true;}
        bool clear=LaborDayProgress.Count<4, till=!clear&&LaborDayProgress.Total(LaborDayProgress.Tilled)<6;
        Point[] points=clear?clearing:till?tilling:sowing;
        bool[] flags=clear?LaborDayProgress.Cleared:till?LaborDayProgress.Tilled:LaborDayProgress.Sown;
        if(LaborDayProgress.Total(flags)==points.Length){Cancel();return false;}
        int nearest=-1;float distance=interactionRadius;
        for(int i=0;i<points.Length;i++)if(!flags[i]&&points[i].anchor!=null){float d=Vector2.Distance(player.transform.position,points[i].anchor.position);if(d<distance){distance=d;nearest=i;}}
        if (nearest < 0)
        {
            Cancel();
            if (!controller.ShowRationRestriction()) Hide(label);
            return true;
        }
        string hint=till?"[按住 F] 翻土":clear?(points[nearest].before!=null && points[nearest].before.name=="Stone"?"[F] 搬除石塊":"[F] 拔除雜草"):"[F] 播種";
        Prompt(label,hint,points[nearest].anchor.position);
        var keyboard=Keyboard.current;if(keyboard==null)return true;
        if(till){if(!StoryInput.InteractHeld){Cancel();return true;}if(held!=nearest){Cancel();held=nearest;}elapsed+=dt;holdBar.SetActive(true);holdFill.fillAmount=Mathf.Clamp01(elapsed/tillSeconds);if(elapsed<tillSeconds)return true;flags[nearest]=true;}
        else if(StoryInput.TryInteract()){
            if(clear){Hide(label);Cancel();StartCoroutine(Feedback(points[nearest],nearest,true));return true;}
            flags[nearest]=true;
        }else return true;
        StoryProgress.Save();
        Hide(label);Refresh();
        if (presentation != null)
            presentation.CompleteAt(points[nearest].anchor.position,
                LaborDayProgress.Total(flags) == points.Length ? (till ? "翻土完成" : "播種完成") : null);
        StartCoroutine(Feedback(points[nearest],nearest,false));
        return true;
    }
    IEnumerator Feedback(Point point,int index,bool clearingAction)
    {
        feedbackActive=true;
        animated=(clearingAction?point.before:point.after)?.transform;
        if(animated!=null){savedPosition=animated.localPosition;savedScale=animated.localScale;savedRotation=animated.localRotation;}
        bool stone=point.before!=null && point.before.name=="Stone";
        for(float time=0;time<.18f;time+=Time.deltaTime){
            if(animated!=null){float wave=Mathf.Sin(time/.18f*Mathf.PI*4)*(1-time/.18f);
                if(clearingAction){animated.localPosition=savedPosition+Vector3.right*wave*(stone ? .035f : .02f);animated.localRotation=savedRotation*Quaternion.Euler(0,0,wave*(stone?1.5f:5));}
                else animated.localScale=savedScale*(1+.07f*Mathf.Sin(time/.18f*Mathf.PI));
            }
            yield return null;
        }
        RestoreFeedback();
        if (clearingAction && LaborDayProgress.TryClear(index))
        {
            Refresh();
            if (presentation != null)
                presentation.CompleteAt(point.anchor.position, LaborDayProgress.Count == clearing.Length ? "荒地已清理完成" : null);
        }
        feedbackActive=false;
    }
    void RestoreFeedback(){if(animated!=null){animated.localPosition=savedPosition;animated.localScale=savedScale;animated.localRotation=savedRotation;}animated=null;}
    IEnumerator Patrol(LaborDayController controller)
    {
        patrolling=true;
        if(soldier!=null)foreach(var waypoint in patrolWaypoints){if(waypoint==null)continue;while(Vector2.Distance(soldier.position,waypoint.position)>.03f){soldier.position=Vector3.MoveTowards(soldier.position,waypoint.position,patrolSpeed*Time.deltaTime);yield return null;}}
        controller.Talk("巡查軍人",controller.soldierPortrait,new[]{"這一組的進度如何？","翻好的地還不夠。播種也要全部做完。","沒有完成工作的人不准離開，所有人都要遵守分配。","帶隊的，確認每一段都做完，再讓他們去領配給。"},()=>{LaborDayProgress.PatrolHeard=true;StoryProgress.Save();patrolling=false;});
    }
    void OnDisable(){Cancel();StopAllCoroutines();RestoreFeedback();feedbackActive=false;patrolling=false;if(presentation!=null)presentation.HidePrompt();}
}
