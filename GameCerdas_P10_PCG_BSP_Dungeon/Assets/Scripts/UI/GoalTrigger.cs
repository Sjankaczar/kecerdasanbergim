using UnityEngine;

public class GoalTrigger : MonoBehaviour
{
    private bool reached;

    private void OnTriggerEnter(Collider other)
    {
        if (reached || !other.CompareTag("Player"))
        {
            return;
        }

        reached = true;
        SeedDisplayUI display = FindAnyObjectByType<SeedDisplayUI>();
        if (display != null)
        {
            display.ShowGoalReached();
        }
    }
}
