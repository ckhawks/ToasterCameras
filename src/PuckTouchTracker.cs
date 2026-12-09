// PuckTouchTracker.cs
//
// Who last touched each live puck, as seen from this client.
//
// Up to b1235 this came from the puck's NetworkObjectCollisionRecorder buffer
// (Puck.GetPlayerCollisions), which the server wrote and synced to everyone.
// b1572 removed it: touch history is server-only now (CollisionReporter,
// PuckControl, the PuckTouched event), and on a client the puck and sticks are
// kinematic, so Unity collision callbacks never fire for them either.
//
// So we approximate a touch geometrically: any stick or player-body collider
// overlapping a small sphere around the puck counts as touching it, with stick
// contacts preferred over body contacts. A held puck refreshes its touch time
// every frame, so "last touch" means "last frame anyone was on it".

using System.Collections.Generic;
using UnityEngine;

namespace ToasterCameras;

public static class PuckTouchTracker
{
    public struct Touch
    {
        public Player Player;
        public float Time;
    }

    // Extra reach beyond the puck's own radius. Covers the gap between the
    // interpolated client poses of puck and stick, which never quite overlap.
    private const float TouchMargin = 0.05f;
    private const float FallbackPuckRadius = 0.15f;

    private static readonly Collider[] overlapBuffer = new Collider[32];
    private static readonly Dictionary<Puck, Touch> lastTouch = new();
    private static readonly List<Puck> staleKeys = new();
    private static int lastUpdatedFrame = -1;

    // Safe to call from several features per frame; only the first call does work.
    public static void UpdateAll()
    {
        if (Time.frameCount == lastUpdatedFrame) return;
        lastUpdatedFrame = Time.frameCount;

        var pucks = PuckRegistry.GetPucks(false);
        for (var i = 0; i < pucks.Count; i++) Poll(pucks[i]);

        // Drop entries for pucks that have since been destroyed.
        foreach (var key in lastTouch.Keys)
            if (key == null) staleKeys.Add(key);
        for (var i = 0; i < staleKeys.Count; i++) lastTouch.Remove(staleKeys[i]);
        staleKeys.Clear();
    }

    public static bool TryGetLastTouch(Puck puck, out Touch touch)
    {
        touch = default;
        if (puck == null) return false;
        UpdateAll();
        return lastTouch.TryGetValue(puck, out touch) && touch.Player != null;
    }

    private static void Poll(Puck puck)
    {
        if (puck == null || puck.IsReplay) return;

        var radius = GetPuckRadius(puck) + TouchMargin;
        var count = Physics.OverlapSphereNonAlloc(
            puck.transform.position,
            radius,
            overlapBuffer,
            ~0,
            QueryTriggerInteraction.Ignore);

        Player toucher = null;
        for (var i = 0; i < count; i++)
        {
            var col = overlapBuffer[i];
            if (col == null) continue;

            // Stick and PlayerBody sit on the rigidbody root; the hit collider can
            // be a child of it.
            var go = col.attachedRigidbody != null ? col.attachedRigidbody.gameObject : col.gameObject;
            var player = PlayerUtils.GetContactPlayer(go, out var stick);
            if (player == null || player.IsReplay) continue;

            toucher = player;
            if (stick != null) break;
        }

        if (toucher != null)
            lastTouch[puck] = new Touch { Player = toucher, Time = Time.time };
    }

    private static float GetPuckRadius(Puck puck)
    {
        var col = puck.StickCollider;
        if (col == null) return FallbackPuckRadius;
        var extents = col.bounds.extents;
        return Mathf.Max(extents.x, extents.z);
    }
}
