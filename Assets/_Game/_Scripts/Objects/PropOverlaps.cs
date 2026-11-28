using System.Collections.Generic;
using UnityEngine;

namespace RatGame
{
    /// <summary>
    /// Art kitchens put props inside each other: plates stacked into one another, a pot in a pan's solid box, knives in a
    /// block. Free, such pairs push apart the moment anything wakes them and fling props across the room (and wake the
    /// homeowner). When the scene starts, every pair of moving props that already overlaps stops colliding with each
    /// other; everything else collides as usual, so props can still be knocked off and land on each other.
    /// </summary>
    public class PropOverlaps : MonoBehaviour
    {
        [Tooltip("Pairs overlapping deeper than this (metres) stop colliding with each other")]
        public float minDepth = 0.002f;

        public int IgnoredPairs { get; private set; }

        void Awake()
        {
            var colliders = new List<Collider>();
            foreach (var body in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            {
                if (body.GetComponent<NoiseMaker>() == null && body.GetComponent<Carryable>() == null) continue;
                foreach (var c in body.GetComponentsInChildren<Collider>())
                    if (c.enabled && !c.isTrigger) colliders.Add(c);
            }

            Physics.SyncTransforms();
            for (int i = 0; i < colliders.Count; i++)
            {
                var a = colliders[i];
                for (int j = i + 1; j < colliders.Count; j++)
                {
                    var b = colliders[j];
                    if (a.attachedRigidbody == b.attachedRigidbody) continue;
                    if (!a.bounds.Intersects(b.bounds)) continue;
                    if (!Physics.ComputePenetration(a, a.transform.position, a.transform.rotation,
                                                    b, b.transform.position, b.transform.rotation, out _, out float depth)) continue;
                    if (depth < minDepth) continue;
                    Physics.IgnoreCollision(a, b, true);
                    IgnoredPairs++;
                }
            }
        }
    }
}
