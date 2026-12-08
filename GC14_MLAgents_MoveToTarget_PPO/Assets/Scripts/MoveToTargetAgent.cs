using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Learns to reach a randomly positioned target while staying on the platform.
/// Observation order: target dx, target dz, normalized distance, velocity x, velocity z.
/// Actions: continuous force in x and z, each in [-1, 1].
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class MoveToTargetAgent : Agent
{
    [Header("Environment")]
    [SerializeField] private Transform target;
    [SerializeField] private float arenaHalfExtent = 6f;
    [SerializeField] private float targetMargin = 1f;
    [SerializeField] private float spawnHeight = 0.55f;

    [Header("Movement")]
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float maxSpeed = 5f;

    [Header("Rewards")]
    [SerializeField] private float stepPenalty = -0.001f;
    [SerializeField] private float targetReward = 1f;
    [SerializeField] private float fallPenalty = -1f;
    [SerializeField] private float progressRewardScale = 2f;

    private Rigidbody body;
    private bool episodeEnding;
    private float previousNormalizedDistance;

    public int SuccessfulEpisodeCount { get; private set; }
    public int FallenEpisodeCount { get; private set; }
    public int SuccessfulStepTotal { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        body = GetComponent<Rigidbody>();
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    public override void OnEpisodeBegin()
    {
        episodeEnding = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;

        Vector3 spawn = RandomArenaPosition(spawnHeight);
        Vector3 goal = RandomArenaPosition(target.position.y);
        int attempts = 0;
        while (Vector3.Distance(new Vector3(spawn.x, 0f, spawn.z), new Vector3(goal.x, 0f, goal.z)) < 3f && attempts++ < 20)
            goal = RandomArenaPosition(target.position.y);

        transform.position = spawn;
        transform.rotation = Quaternion.identity;
        target.position = goal;
        previousNormalizedDistance = GetNormalizedDistance();
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        Vector3 relative = target.position - transform.position;
        float maxDistance = Mathf.Sqrt(2f) * arenaHalfExtent * 2f;
        sensor.AddObservation(Mathf.Clamp(relative.x / (arenaHalfExtent * 2f), -1f, 1f));
        sensor.AddObservation(Mathf.Clamp(relative.z / (arenaHalfExtent * 2f), -1f, 1f));
        sensor.AddObservation(Mathf.Clamp01(new Vector2(relative.x, relative.z).magnitude / maxDistance));
        sensor.AddObservation(Mathf.Clamp(body.linearVelocity.x / maxSpeed, -1f, 1f));
        sensor.AddObservation(Mathf.Clamp(body.linearVelocity.z / maxSpeed, -1f, 1f));
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        AddReward(stepPenalty);
        float currentNormalizedDistance = GetNormalizedDistance();
        AddReward((previousNormalizedDistance - currentNormalizedDistance) * progressRewardScale);
        previousNormalizedDistance = currentNormalizedDistance;

        Vector3 force = new Vector3(actions.ContinuousActions[0], 0f, actions.ContinuousActions[1]);
        body.AddForce(force * acceleration, ForceMode.Acceleration);

        Vector3 horizontalVelocity = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
        if (horizontalVelocity.sqrMagnitude > maxSpeed * maxSpeed)
        {
            horizontalVelocity = horizontalVelocity.normalized * maxSpeed;
            body.linearVelocity = new Vector3(horizontalVelocity.x, body.linearVelocity.y, horizontalVelocity.z);
        }

        if (!episodeEnding && transform.position.y < -1f)
        {
            episodeEnding = true;
            FallenEpisodeCount++;
            SetReward(fallPenalty);
            EndEpisode();
        }
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var actions = actionsOut.ContinuousActions;
        actions[0] = 0f;
        actions[1] = 0f;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) actions[0] -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) actions[0] += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) actions[1] -= 1f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) actions[1] += 1f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (episodeEnding || !other.transform.IsChildOf(target) && other.transform != target)
            return;

        episodeEnding = true;
        SuccessfulEpisodeCount++;
        SuccessfulStepTotal += StepCount;
        AddReward(targetReward);
        EndEpisode();
    }

    private Vector3 RandomArenaPosition(float y)
    {
        float limit = arenaHalfExtent - targetMargin;
        return new Vector3(Random.Range(-limit, limit), y, Random.Range(-limit, limit));
    }

    private float GetNormalizedDistance()
    {
        float maxDistance = Mathf.Sqrt(2f) * arenaHalfExtent * 2f;
        Vector3 relative = target.position - transform.position;
        return Mathf.Clamp01(new Vector2(relative.x, relative.z).magnitude / maxDistance);
    }
}
