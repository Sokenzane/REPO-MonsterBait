using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

namespace MonsterBait
{
    internal enum BaitState { Idle = 0, Winding = 1, Show = 2, Done = 3 }
    internal enum ShowKind { Cymbals = 0, Disco = 1, Fanfare = 2, Breakdance = 3 }

    /// <summary>
    /// The bait robot. The host runs the rules: switch it on (E while holding it) and it winds itself up,
    /// then plays a random show for ShowSeconds while <see cref="Lure"/> pulls monsters to it. Switching it
    /// off or picking it into the inventory pauses it; the time left is kept. When the time is up it winds
    /// down, falls over and breaks. In the shop it only plays a short demo and never breaks.
    /// Every client animates its own copy from the state the host sends (state, show, time left).
    /// </summary>
    internal sealed class BaitItem : MonoBehaviour
    {
        internal static readonly List<BaitItem> All = new List<BaitItem>();
        const float WindDown = 1.6f, BreakDelay = .9f, ShopDemo = 6f;

        PhotonView view;
        ItemToggle toggle;
        ItemAttributes attributes;
        ItemEquippable equippable;
        PhysGrabObject grab;
        PhysGrabObjectImpactDetector impact;
        Rigidbody rb;

        internal BaitState State { get; private set; }
        internal ShowKind Show { get; private set; }
        internal float Remaining { get; private set; }
        internal bool InShop { get; private set; }
        internal bool Luring => State == BaitState.Show && !InShop && Remaining > WindDown * .5f && !Equipped;
        internal Vector3 Position => transform.position;
        internal bool Equipped => equippable && (equippable.isEquipped || equippable.wasEquippedTimer > 0f);

        float timer, doneAt;
        bool broken;
        BaitView look;

        void Awake()
        {
            view = GetComponent<PhotonView>();
            toggle = GetComponent<ItemToggle>();
            attributes = GetComponent<ItemAttributes>();
            equippable = GetComponent<ItemEquippable>();
            grab = GetComponent<PhysGrabObject>();
            impact = GetComponent<PhysGrabObjectImpactDetector>();
            rb = GetComponent<Rigidbody>();
            var visual = transform.Find("BaitVisual");
            look = new BaitView(this, visual ? visual : transform);
        }

        void Start()
        {
            InShop = SemiFunc.RunIsShop() || (RunManager.instance && RunManager.instance.levelIsShop);
            Remaining = FullTime;
            All.Add(this);
        }

        void OnDestroy()
        {
            All.Remove(this);
            look?.Dispose();
        }

        float FullTime => InShop ? Mathf.Min(ShopDemo, ModConfig.ShowSeconds.Value) : ModConfig.ShowSeconds.Value;
        static bool Host => SemiFunc.IsMasterClientOrSingleplayer();

        void Update()
        {
            float dt = Time.deltaTime;
            if (Host) HostLogic(dt);
            else if (State == BaitState.Show) Remaining = Mathf.Max(0, Remaining - dt);
            look.Tick(dt);
        }

        void HostLogic(float dt)
        {
            bool on = toggle && toggle.toggleState;
            switch (State)
            {
                case BaitState.Idle:
                    if (on && !Equipped)
                    {
                        if (Remaining >= FullTime - .01f) Show = PickShow();
                        timer = ModConfig.FuseSeconds.Value;
                        Send(BaitState.Winding);
                    }
                    break;
                case BaitState.Winding:
                    if (!on || Equipped) { Send(BaitState.Idle); break; }
                    timer -= dt;
                    if (timer <= 0f)
                    {
                        Send(BaitState.Show);
                        if (!InShop) Lure.ShowStarted(this);
                    }
                    break;
                case BaitState.Show:
                    if (!on || Equipped) { Send(BaitState.Idle); break; }
                    Remaining -= dt;
                    if (Remaining <= 0f) { Remaining = 0; doneAt = Time.time; Send(BaitState.Done); }
                    break;
                case BaitState.Done:
                    if (broken || Time.time - doneAt < BreakDelay) break;
                    broken = true;
                    Finish();
                    break;
            }
        }

        void FixedUpdate()
        {
            if (!Host || !rb || rb.isKinematic) return;
            // Stand up straight to perform (yaw is kept), unless someone is holding it.
            if ((State == BaitState.Show || State == BaitState.Winding) && grab && !grab.grabbed && !Equipped)
            {
                var fwd = Vector3.ProjectOnPlane(rb.rotation * Vector3.forward, Vector3.up);
                if (fwd.sqrMagnitude < .01f) fwd = Vector3.ProjectOnPlane(rb.rotation * Vector3.up, Vector3.up);
                if (fwd.sqrMagnitude < .01f) fwd = Vector3.forward;
                var upright = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, upright, 8f * Time.fixedDeltaTime));
                rb.angularVelocity *= .8f;
            }
        }

        /// <summary>Show over: break it (levels) or rewind it for the next customer (shop).</summary>
        void Finish()
        {
            if (InShop)
            {
                Remaining = FullTime;
                broken = false;
                if (toggle) toggle.ToggleItem(false);
                Send(BaitState.Idle);
                return;
            }
            if (attributes && !string.IsNullOrEmpty(attributes.instanceName) && StatsManager.instance && StatsManager.instance.item.ContainsKey(attributes.instanceName))
                StatsManager.instance.ItemRemove(attributes.instanceName);
            if (impact) impact.DestroyObject(true, true);
            else if (SemiFunc.IsMultiplayer()) PhotonNetwork.Destroy(gameObject);
            else Destroy(gameObject);
        }

        static ShowKind PickShow()
        {
            var pool = new List<ShowKind>(4);
            if (ModConfig.ShowCymbals.Value) pool.Add(ShowKind.Cymbals);
            if (ModConfig.ShowDisco.Value) pool.Add(ShowKind.Disco);
            if (ModConfig.ShowFanfare.Value) pool.Add(ShowKind.Fanfare);
            if (ModConfig.ShowBreakdance.Value) pool.Add(ShowKind.Breakdance);
            if (pool.Count == 0) pool.Add(ShowKind.Cymbals);
            return pool[Random.Range(0, pool.Count)];
        }

        /// <summary>Dev: start now with a given show (host).</summary>
        internal void ForceShow(ShowKind kind)
        {
            if (!Host) return;
            Show = kind;
            Remaining = FullTime;
            if (toggle && !toggle.toggleState) toggle.ToggleItem(true);
            Send(BaitState.Show);
            if (!InShop) Lure.ShowStarted(this);
        }

        void Send(BaitState s)
        {
            if (SemiFunc.IsMultiplayer() && view && view.ViewID != 0)
                view.RPC(nameof(MonsterBaitStateRPC), RpcTarget.All, (int)s, (int)Show, Remaining);
            else
                Apply(s, Show, Remaining);
        }

        [PunRPC]
        void MonsterBaitStateRPC(int state, int show, float remaining, PhotonMessageInfo info = default)
        {
            if (!SemiFunc.MasterOnlyRPC(info)) return;
            Apply((BaitState)state, (ShowKind)show, remaining);
        }

        void Apply(BaitState s, ShowKind show, float remaining)
        {
            var before = State;
            State = s;
            Show = show;
            Remaining = remaining;
            look.Changed(before, s);
        }
    }
}
