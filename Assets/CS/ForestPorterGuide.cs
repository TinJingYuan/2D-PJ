using UnityEngine;

[DisallowMultipleComponent]
public sealed class ForestPorterGuide : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private SpriteRenderer artwork;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform[] route;
    [SerializeField, Min(.1f)] private float speed = 3.1f;
    [SerializeField, Min(.1f)] private float waitDistance = 2.2f;
    [SerializeField, Min(.1f)] private float resumeDistance = 1.55f;
    [SerializeField, Min(.1f)] private float arrivalDistance = 1.35f;

    private static readonly int Moving = Animator.StringToHash("IsMoving");
    private const string CheckpointPrefix = "TRUTH_PORTER_GUIDE_WAYPOINT_";
    private Transform player;
    private int waypoint;
    private bool leading, waiting;

    public bool ReachedEnd => waypoint == route.Length &&
        Vector2.Distance(body.position, player.position) <= arrivalDistance;

    public void Prepare(Transform follower, bool arrived)
    {
        player = follower;
        int savedWaypoint = 0;
        if (arrived) savedWaypoint = route.Length - 1;
        else
            for (int i = 1; i < route.Length; i++)
                if (GameFlag.Has(CheckpointPrefix + i)) savedWaypoint = i;
        waypoint = savedWaypoint + 1;
        body.position = route[savedWaypoint].position;
        leading = waiting = false;
        animator.SetBool(Moving, false);
    }

    public void Begin()
    {
        leading = true;
    }

    public void Stop()
    {
        leading = false;
        animator.SetBool(Moving, false);
    }

    private void FixedUpdate()
    {
        bool moving = leading && waypoint < route.Length;
        if (moving)
        {
            float distance = Vector2.Distance(body.position, player.position);
            waiting = distance > (waiting ? resumeDistance : waitDistance);
            moving = !waiting;
        }

        if (moving)
        {
            Vector2 target = route[waypoint].position;
            Vector2 delta = target - body.position;
            if (Mathf.Abs(delta.x) > .08f) artwork.flipX = delta.x < 0f;
            Vector2 next = Vector2.MoveTowards(body.position, target, speed * Time.fixedDeltaTime);
            body.MovePosition(next);
            if (next == target)
            {
                GameFlag.Set(CheckpointPrefix + waypoint);
                waypoint++;
            }
        }
        animator.SetBool(Moving, moving);
    }

    private void OnDrawGizmosSelected()
    {
        if (route == null) return;
        Gizmos.color = new Color(.8f, .7f, .35f);
        for (int i = 1; i < route.Length; i++)
            if (route[i - 1] != null && route[i] != null)
                Gizmos.DrawLine(route[i - 1].position, route[i].position);
    }
}
