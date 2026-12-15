using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace TrollBossEncounter
{
    [DisallowMultipleComponent]
    public sealed class TrollBoss : MonoBehaviour
    {
        [Header("References")]
        public Transform player;
        public Animator animator;
        public Transform visual;
        public CapsuleCollider hitCollider;
        public AudioSource audioSource;
        [Header("Health and movement")]
        public string bossName = "THE TROLL KING";
        [Min(1)] public int maxHealth = 850;
        [Range(.1f,.9f)] public float phaseTwoAt = .5f;
        [Min(1)] public float aggroDistance = 13f, arenaRadius = 20f;
        [Min(.1f)] public float walkSpeed = 2.3f, runSpeed = 3.5f, turnSpeed = 540f;
        [Header("Attacks")]
        [Min(.1f)] public float strikeRange = 3.1f, smashRange = 4.1f;
        [Min(1)] public int strikeDamage = 20, heavyDamage = 28, smashDamage = 34;
        [Min(.1f)] public float recovery = .95f, minimumWindup = .42f;
        [Range(.1f,.9f)] public float attack1Impact = .52f, attack2Impact = .58f, attack3Impact = .6f;
        [Min(1f)] public float phaseSpeed = 1.3f, phaseDamage = 1.25f;
        [Min(.1f)] public float verticalTolerance = 2.5f;
        [Header("Grounding (flat arena recommended)")]
        public bool snapToGround = false;
        public LayerMask groundLayers = ~0;
        [Min(.1f)] public float groundProbe = 1f;
        [Header("Presentation")]
        public bool showHealthBar = true, showTelegraphs = true, showDamageNumbers = true;
        public AudioClip strikeSound, heavySound, smashSound, hitSound, enrageSound, deathSound;
        [Header("Events")]
        public UnityEvent onPhaseTwo = new UnityEvent(), onDefeated = new UnityEvent();
        [Header("Debug")]
        public bool logDamage = true;
        [Header("Combat stability V1.2")]
        public bool stabilizeRigRoot = true;
        [Range(1f,45f)] public float attackFacingTolerance = 12f;
        public bool logAttackPosition = false;
        public int CurrentHealth { get; private set; }
        public bool IsDead { get; private set; }
        public bool PhaseTwo { get; private set; }
        public bool Engaged { get; private set; }
        Vector3 spawn, visualPos, visualScale;
        Quaternion visualRot;
        Transform rigRoot;
        Vector3 rigRootPosition, attackAnchor;
        Quaternion attackRotation;
        bool attackAnchored;
        PlayerHealth targetHealth;
        bool busy, alternateIdle, alternateHit;
        int lastAttack = -1;
        float nextAttack, nextFlinch, nextIdle, nextSearch, damageUntil;
        int damageShown;
        string currentState;
        Coroutine action;
        LineRenderer ring;
        Material ringMaterial;

        void Awake()
        {
            CurrentHealth = Mathf.Max(1, maxHealth);
            spawn = transform.position;
            if (!animator) animator = GetComponentInChildren<Animator>(true);
            if (!visual && animator) visual = animator.transform;
            if (visual) { visualPos=visual.localPosition; visualRot=visual.localRotation; visualScale=visual.localScale; }
            if (animator) { animator.applyRootMotion=false; animator.cullingMode=AnimatorCullingMode.AlwaysAnimate; }
            // The source FBX has Monster_anim/Bone as its internal rig root.
            // Capture its imported rest translation (identical to the idle root).
            if (animator)
            {
                foreach (Transform t in animator.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Bone" && t != animator.transform)
                    { rigRoot=t; rigRootPosition=t.localPosition; break; }
            }
            if (!hitCollider) hitCollider=GetComponent<CapsuleCollider>();
            if (hitCollider) hitCollider.enabled=true;
            if (!audioSource) audioSource=GetComponent<AudioSource>();
            ResolvePlayer();
            Play("Idle",0,true); nextIdle=Time.time+5f;
        }
        void LateUpdate()
        {
            // Keep the gameplay root, collider and warning area together throughout a swing.
            if (attackAnchored && !IsDead)
                transform.SetPositionAndRotation(attackAnchor, attackRotation);
            if (visual && visual != transform) { visual.localPosition=visualPos; visual.localRotation=visualRot; visual.localScale=visualScale; }
            // Imported internal root translations can move the mesh even with
            // Animator.applyRootMotion disabled. Leave all limb curves untouched.
            if (stabilizeRigRoot && rigRoot && !IsDead)
                rigRoot.localPosition=rigRootPosition;
        }
        void ResolvePlayer()
        {
            if (player) { targetHealth=player.GetComponentInParent<PlayerHealth>(); if (!targetHealth) targetHealth=player.GetComponentInChildren<PlayerHealth>(); }
            else { targetHealth=FindFirstObjectByType<PlayerHealth>(); if (targetHealth) player=targetHealth.transform; }
            if (targetHealth) player=targetHealth.transform;
        }
        void Update()
        {
            if (IsDead) return;
            if ((!player || !targetHealth) && Time.time>=nextSearch) { nextSearch=Time.time+1f; ResolvePlayer(); }
            if (busy) return;
            if (!player || !targetHealth || targetHealth.IsDead) { Idle(); return; }
            Vector3 delta=Flat(player.position-transform.position);
            float distance=delta.magnitude;
            if (!Engaged && distance<=aggroDistance && Mathf.Abs(player.position.y-transform.position.y)<=verticalTolerance) Engaged=true;
            if (!Engaged) { Idle(); return; }
            if (Flat(player.position-spawn).magnitude>arenaRadius)
            {
                Vector3 back=Flat(spawn-transform.position);
                if (back.magnitude>.12f) { Face(back); Move(back,walkSpeed,0f); Play("Walk"); }
                else { Engaged=false; Idle(); }
                return;
            }
            // Recovery is stationary. Do not orbit/chase as the attack transitions.
            if (Time.time<nextAttack) { Play("Stance"); return; }
            Face(delta);
            bool aligned=delta.sqrMagnitude<.0001f || Vector3.Angle(transform.forward,delta)<=attackFacingTolerance;
            if (aligned && distance<=strikeRange && Mathf.Abs(player.position.y-transform.position.y)<=verticalTolerance)
            {
                int pick=UnityEngine.Random.value<(PhaseTwo ? .48f : .24f)?2:UnityEngine.Random.Range(0,2);
                if (pick==lastAttack) pick=(pick+1)%3;
                lastAttack=pick; action=StartCoroutine(Attack(pick));
            }
            else if (aligned && PhaseTwo && distance<=smashRange && Mathf.Abs(player.position.y-transform.position.y)<=verticalTolerance)
            { lastAttack=2; action=StartCoroutine(Attack(2)); }
            else if (distance>strikeRange && aligned)
            { Move(delta,PhaseTwo?runSpeed:walkSpeed,strikeRange*.90f); Play(PhaseTwo?"Run":"Walk"); }
            else Play("Stance");
        }
        void Idle()
        {
            if (currentState!="Idle" && currentState!="Idle2") { Play("Idle"); nextIdle=Time.time+5f; return; }
            if (Time.time>=nextIdle) { alternateIdle=!alternateIdle; Play(alternateIdle?"Idle2":"Idle"); nextIdle=Time.time+UnityEngine.Random.Range(5f,8f); }
        }
        static Vector3 Flat(Vector3 v) { v.y=0; return v; }
        void Face(Vector3 d) { if (d.sqrMagnitude>.0001f) transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(d),turnSpeed*Time.deltaTime); }
        void Move(Vector3 d,float speed,float stop)
        {
            float step=Mathf.Min(Mathf.Max(0,d.magnitude-stop),speed*Time.deltaTime);
            Vector3 p=transform.position+d.normalized*step;
            if (Flat(p-spawn).magnitude>arenaRadius+.01f) return;
            if (snapToGround)
            {
                RaycastHit[] ground=Physics.RaycastAll(p+Vector3.up*groundProbe,Vector3.down,groundProbe*2f,groundLayers,QueryTriggerInteraction.Ignore);
                float nearest=float.PositiveInfinity;
                foreach (var h in ground)
                {
                    if (h.collider.transform.IsChildOf(transform) || (player && h.collider.transform.IsChildOf(player)) || h.normal.y<.6f) continue;
                    if (h.distance<nearest) { nearest=h.distance; p.y=h.point.y; }
                }
            }
            transform.position=p;
        }
        void Play(string state,float blend=.12f,bool force=false)
        {
            if (!force && state==currentState) return;
            if (!animator || !animator.runtimeAnimatorController) return;
            int hash=Animator.StringToHash("Base Layer."+state);
            if (!animator.HasState(0,hash)) return;
            currentState=state;
            if (blend<=0) animator.Play(hash,0,0); else animator.CrossFadeInFixedTime(hash,blend,0,0);
        }
        float ClipLength(string state)
        {
            if (animator && animator.runtimeAnimatorController)
                foreach (var clip in animator.runtimeAnimatorController.animationClips) if (clip.name=="Troll_"+state) return Mathf.Max(.1f,clip.length);
            return .8f;
        }
        IEnumerator Attack(int kind)
        {
            busy=true;
            attackAnchor=transform.position;
            attackRotation=transform.rotation;
            attackAnchored=true;
            if (logAttackPosition) Debug.Log("Troll attack "+(kind+1)+" anchored at "+attackAnchor.ToString("F3"),this);
            bool smash=kind==2;
            string state=kind==0?"Attack1":kind==1?"Attack2":"Attack3";
            float radius=smash?smashRange:strikeRange;
            float fraction=kind==0?attack1Impact:kind==1?attack2Impact:attack3Impact;
            fraction=Mathf.Clamp(fraction,.1f,.9f);
            float speed=PhaseTwo?phaseSpeed:1f;
            float clip=ClipLength(state);
            float duration=Mathf.Max(clip/speed,minimumWindup/fraction);
            float impact=duration*fraction;
            if (animator) animator.speed=clip/duration;
            Vector3 origin=transform.position, facing=transform.forward;
            ShowRing(origin,radius,smash,facing);
            Play(state,.04f,true);
            yield return new WaitForSeconds(impact);
            HideRing(); Sound(kind==0?strikeSound:kind==1?heavySound:smashSound);
            if (!IsDead && player && targetHealth && !targetHealth.IsDead)
            {
                Vector3 d=Flat(player.position-origin);
                if (d.magnitude<=radius && Mathf.Abs(player.position.y-origin.y)<=verticalTolerance && (smash || d.sqrMagnitude<.001f || Vector3.Dot(facing,d.normalized)>=.15f))
                    targetHealth.TakeDamage(Mathf.RoundToInt((kind==0?strikeDamage:kind==1?heavyDamage:smashDamage)*(PhaseTwo?phaseDamage:1f)));
            }
            yield return new WaitForSeconds(Mathf.Max(.02f,duration-impact));
            if (animator) animator.speed=1f;
            Play("Stance");
            // Keep position and facing locked through the full recovery blend.
            nextAttack=Time.time+recovery/speed;
            yield return new WaitForSeconds(Mathf.Max(.02f,recovery/speed));
            if (logAttackPosition) Debug.Log("Troll attack "+(kind+1)+" ended at "+transform.position.ToString("F3"),this);
            attackAnchored=false;
            busy=false; action=null;
        }
        public void TakeDamage(int amount)
        {
            if (IsDead || amount<=0) return;
            int before=CurrentHealth;
            CurrentHealth=Mathf.Max(0,CurrentHealth-amount); Engaged=true;
            damageShown=before-CurrentHealth; damageUntil=Time.time+.8f;
            Sound(hitSound);
            if (logDamage) Debug.Log("Troll hit: "+damageShown+" | HP: "+CurrentHealth+"/"+maxHealth,this);
            if (CurrentHealth<=0) { Die(); return; }
            if (!PhaseTwo && CurrentHealth<=maxHealth*phaseTwoAt) { PhaseTwo=true; Sound(enrageSound); onPhaseTwo.Invoke(); }
            if (!busy && Time.time>=nextFlinch) { nextFlinch=Time.time+1.3f; action=StartCoroutine(Flinch()); }
        }
        IEnumerator Flinch()
        {
            busy=true; alternateHit=!alternateHit;
            string state=alternateHit?"Hit":"Hit2";
            Play(state,.04f,true); yield return new WaitForSeconds(ClipLength(state));
            busy=false; action=null; Play("Stance");
        }
        void Die()
        {
            IsDead=true; Engaged=false; busy=true; attackAnchored=false;
            if (action!=null) StopCoroutine(action);
            HideRing(); if (hitCollider) hitCollider.enabled=false;
            if (animator) animator.speed=1f;
            Sound(deathSound); Play("Death",.04f,true); action=StartCoroutine(FinishDeath());
        }
        IEnumerator FinishDeath() { yield return new WaitForSeconds(ClipLength("Death")+.1f); action=null; onDefeated.Invoke(); }
        void Sound(AudioClip c) { if (audioSource && c) audioSource.PlayOneShot(c); }
        void ShowRing(Vector3 center,float radius,bool smash,Vector3 facing)
        {
            if (!showTelegraphs) return;
            if (!ring)
            {
                GameObject g=new GameObject("Attack warning"); g.transform.SetParent(transform,false);
                ring=g.AddComponent<LineRenderer>(); ring.useWorldSpace=true; ring.widthMultiplier=.08f; ring.loop=true;
                Shader shader=Shader.Find("Sprites/Default"); if (!shader) shader=Shader.Find("Universal Render Pipeline/Unlit");
                if (shader) { ringMaterial=new Material(shader); ring.sharedMaterial=ringMaterial; }
            }
            Color c=smash?new Color(1,.22f,.12f):new Color(1,.65f,.12f);
            ring.startColor=ring.endColor=c;
            if (ringMaterial) { if (ringMaterial.HasProperty("_Color")) ringMaterial.SetColor("_Color",c); if (ringMaterial.HasProperty("_BaseColor")) ringMaterial.SetColor("_BaseColor",c); }
            int n=64; ring.positionCount=smash?n:n+1;
            Vector3 basePos=center+Vector3.up*.06f;
            if (!smash) ring.SetPosition(0,basePos);
            for(int i=0;i<n;i++)
            {
                float angle=smash?i*360f/n:Mathf.Lerp(-Mathf.Acos(.15f)*Mathf.Rad2Deg,Mathf.Acos(.15f)*Mathf.Rad2Deg,i/(n-1f));
                ring.SetPosition(i+(smash?0:1),basePos+Quaternion.AngleAxis(angle,Vector3.up)*facing.normalized*radius);
            }
            ring.enabled=true;
        }
        void HideRing() { if (ring) ring.enabled=false; }
        void OnDestroy() { if (ringMaterial) Destroy(ringMaterial); }
        void OnDisable() { attackAnchored=false; if (action!=null) StopCoroutine(action); action=null; HideRing(); if (!IsDead) { busy=false; currentState=null; if (animator) animator.speed=1f; } }
        void OnGUI()
        {
            if (showHealthBar && Engaged && !IsDead)
            {
                float w=Mathf.Min(Screen.width*.68f,760f),x=(Screen.width-w)*.5f,y=25;
                var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.Clamp(Screen.height/42,16,28),fontStyle=FontStyle.Bold};
                GUI.Label(new Rect(x,y,w,35),bossName+(PhaseTwo?" — ENRAGED":""),style);
                Color old=GUI.color; GUI.color=new Color(.11f,.08f,.08f,.95f); GUI.DrawTexture(new Rect(x,y+36,w,22),Texture2D.whiteTexture);
                GUI.color=PhaseTwo?new Color(.95f,.36f,.08f):new Color(.72f,.14f,.13f);
                GUI.DrawTexture(new Rect(x+2,y+38,(w-4)*Mathf.Clamp01((float)CurrentHealth/Mathf.Max(1,maxHealth)),18),Texture2D.whiteTexture); GUI.color=old;
                style.fontSize=14; GUI.Label(new Rect(x,y+35,w,23),CurrentHealth+" / "+maxHealth,style);
            }
            if (showDamageNumbers && Time.time<damageUntil && Camera.main)
            {
                Vector3 top=hitCollider?hitCollider.bounds.center+Vector3.up*hitCollider.bounds.extents.y:transform.position+Vector3.up*3;
                Vector3 s=Camera.main.WorldToScreenPoint(top+Vector3.up*(.3f+(1-(damageUntil-Time.time)/.8f)*.6f));
                if(s.z>0) { var label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=26,fontStyle=FontStyle.Bold}; label.normal.textColor=new Color(1,.83f,.3f); GUI.Label(new Rect(s.x-65,Screen.height-s.y-18,130,36),"-"+damageShown,label); }
            }
        }
        [ContextMenu("Test: Deal 100 damage (Play Mode)")] void TestDamage(){if(Application.isPlaying) TakeDamage(100);}
        [ContextMenu("Test: Trigger phase two (Play Mode)")] void TestPhase(){if(Application.isPlaying && !IsDead && !PhaseTwo) TakeDamage(Mathf.Max(1,CurrentHealth-Mathf.FloorToInt(maxHealth*phaseTwoAt)));}
        [ContextMenu("Test: Defeat boss (Play Mode)")] void TestDeath(){if(Application.isPlaying) TakeDamage(CurrentHealth);}
        void OnDrawGizmosSelected(){Gizmos.color=Color.yellow;Gizmos.DrawWireSphere(transform.position,strikeRange);Gizmos.color=Color.red;Gizmos.DrawWireSphere(transform.position,smashRange);}
    }
}
