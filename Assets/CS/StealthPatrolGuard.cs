using System.Collections.Generic;
using UnityEngine;

// Timed waypoint loops share the same fixed-step start when the controller resets both guards.
[RequireComponent(typeof(Rigidbody2D))]
public sealed class StealthPatrolGuard : MonoBehaviour
{
    public OfficeInfiltrationController controller;
    public Transform[] approachRoute, escapeRoute;
    public Collider2D[] sightBlockers;
    public LineRenderer sightOutline;
    public SpriteRenderer visual;
    private bool animatedVisual;
    [Min(.1f)] public float speed = .65f, sightDistance = 2.2f;
    [Range(10, 160)] public float sightAngle = 80;
    [Min(0)] public float waypointPause = 1.1f;
    [Tooltip("Seconds from each waypoint to the next. Waypoint Z rotation sets the gaze direction.")]
    public float[] approachBeatSeconds, escapeBeatSeconds;
    [Min(0)] public float escapeSightBonus;
    [Min(0)] public float detectionSeconds = .18f;
    public Vector2 eyeOffset = new Vector2(0, .4f);

    private Rigidbody2D body;
    private Transform[] route;
    private float[] beats;
    private int leg;
    private float elapsed, pause, visibleSeconds, range;
    private readonly List<RaycastHit2D> sightHits = new List<RaycastHit2D>();
    private ContactFilter2D sightFilter;
    private Vector2 facing = Vector2.right;

    private void Awake()
    {
        animatedVisual = visual != null && visual.GetComponent<SoldierStandIdle>() != null;
        body = GetComponent<Rigidbody2D>();
    }

    public void ResetRoute(bool escape)
    {
        if (body == null) body = GetComponent<Rigidbody2D>();
        route = escape ? escapeRoute : approachRoute;
        beats = escape ? escapeBeatSeconds : approachBeatSeconds;
        range = sightDistance + (escape ? escapeSightBonus : 0);
        leg = 0;
        elapsed = visibleSeconds = 0;
        pause = waypointPause;
        int blockerMask = 0;
        if (sightBlockers != null)
            foreach (var blocker in sightBlockers)
                if (blocker != null) blockerMask |= 1 << blocker.gameObject.layer;
        sightFilter.SetLayerMask(blockerMask);
        sightFilter.useTriggers = false;
        if (route == null || route.Length < 2) return;

        body.position = route[0].position;
        transform.position = route[0].position;
        Face(HasTiming ? (Vector2)route[0].right : ((Vector2)route[1].position - body.position).normalized);
        DrawSight();
    }

    private bool HasTiming => beats != null && beats.Length == route.Length;

    private void FixedUpdate()
    {
        if (controller == null || !controller.GuardsRunning || route == null || route.Length < 2) return;
        if (HasTiming)
        {
            elapsed += Time.fixedDeltaTime;
            while (elapsed >= BeatDuration)
            {
                elapsed -= BeatDuration;
                leg = (leg + 1) % route.Length;
            }

            var from = route[leg];
            var to = route[(leg + 1) % route.Length];
            float t = Mathf.SmoothStep(0, 1, elapsed / BeatDuration);
            body.MovePosition(Vector2.Lerp(from.position, to.position, t));
            float heading = Mathf.LerpAngle(from.eulerAngles.z, to.eulerAngles.z, t) * Mathf.Deg2Rad;
            Face(new Vector2(Mathf.Cos(heading), Mathf.Sin(heading)));
            return;
        }

        // Existing untimed routes still work with the original waypoint settings.
        if (pause > 0)
        {
            pause -= Time.fixedDeltaTime;
            return;
        }
        var destination = (Vector2)route[(leg + 1) % route.Length].position;
        var delta = destination - body.position;
        if (delta.sqrMagnitude < .0025f)
        {
            leg = (leg + 1) % route.Length;
            pause = waypointPause;
            return;
        }
        Face(delta.normalized);
        body.MovePosition(Vector2.MoveTowards(body.position, destination, speed * Time.fixedDeltaTime));
    }

    private float BeatDuration => Mathf.Max(.02f, beats[leg]);

    private void Face(Vector2 direction)
    {
        facing = direction;
        if (visual != null && !animatedVisual && Mathf.Abs(facing.x) > .1f)
            visual.flipX = facing.x < 0;
    }

    private void Update()
    {
        DrawSight();
        if (controller == null || !controller.CanDetect || !CanSeePlayer())
        {
            visibleSeconds = 0;
            return;
        }
        visibleSeconds += Time.deltaTime;
        if (visibleSeconds >= detectionSeconds)
            controller.Caught();
    }

    private bool CanSeePlayer()
    {
        Vector2 eye = (Vector2)transform.position + eyeOffset;
        Vector2 target = controller.home.player.transform.position;
        Vector2 delta = target - eye;
        if (delta.sqrMagnitude > range * range || Vector2.Angle(facing, delta) > sightAngle * .5f)
            return false;

        return !IsBlocked(eye, target, out _);
    }

    private bool IsBlocked(Vector2 eye, Vector2 target, out Vector2 point)
    {
        point = target;
        if (sightBlockers == null) return false;
        Physics2D.Linecast(eye, target, sightFilter, sightHits);
        foreach (var hit in sightHits)
        {
            if (System.Array.IndexOf(sightBlockers, hit.collider) < 0) continue;
            point = hit.point;
            return true;
        }
        return false;
    }

    private void DrawSight()
    {
        if (sightOutline == null) return;
        sightOutline.enabled = controller != null && controller.GuardsRunning;
        if (!sightOutline.enabled) return;

        const int segments = 16;
        sightOutline.positionCount = segments + 2;
        Vector2 eye = (Vector2)transform.position + eyeOffset;
        sightOutline.SetPosition(0, eye);
        float angle = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
        for (int i = 0; i <= segments; i++)
        {
            float a = (angle - sightAngle * .5f + sightAngle * i / segments) * Mathf.Deg2Rad;
            Vector2 edge = eye + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * range;
            IsBlocked(eye, edge, out var visibleEdge);
            sightOutline.SetPosition(i + 1, visibleEdge);
        }
    }

    private void OnDrawGizmosSelected()
    {
        DrawRoute(approachRoute, sightDistance, new Color(.8f, .65f, .3f, .6f));
        DrawRoute(escapeRoute, sightDistance + escapeSightBonus, new Color(.95f, .4f, .25f, .6f));
    }

    private void DrawRoute(Transform[] waypoints, float distance, Color color)
    {
        if (waypoints == null) return;
        Gizmos.color = color;
        for (int i = 0; i < waypoints.Length; i++)
        {
            var point = waypoints[i];
            if (point == null) continue;
            var next = waypoints[(i + 1) % waypoints.Length];
            if (next != null) Gizmos.DrawLine(point.position, next.position);

            Vector3 eye = point.position + (Vector3)eyeOffset;
            Vector3 left = Quaternion.Euler(0, 0, sightAngle * .5f) * point.right;
            Vector3 right = Quaternion.Euler(0, 0, -sightAngle * .5f) * point.right;
            Gizmos.DrawLine(eye, eye + left * distance);
            Gizmos.DrawLine(eye, eye + right * distance);
        }
    }
}
