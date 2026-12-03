using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(AssemblyPrototype), typeof(P1BasicDrive))]
[DefaultExecutionOrder(20)]
public sealed class RacePrototype : MonoBehaviour
{
    private enum RaceState
    {
        Ready,
        Running,
        Finished,
        TimeLimit,
        Fell,
        Aborted
    }

    [Serializable]
    private struct Course
    {
        public GameObject terrain;
        public Transform finish;
        public Button choice;
    }

    private readonly struct AttemptResult
    {
        public readonly RaceState Outcome;
        public readonly float Time;
        public readonly float Distance;

        public AttemptResult(RaceState outcome, float time, float distance)
        {
            Outcome = outcome;
            Time = time;
            Distance = distance;
        }
    }

    private struct CourseResults
    {
        public AttemptResult? Latest;
        public AttemptResult? Previous;
    }

    [Serializable]
    private struct ResultColumn
    {
        public Text outcome;
        public Text time;
        public Text distance;

        public void Show(AttemptResult? result)
        {
            outcome.text = result?.Outcome switch
            {
                RaceState.Finished => "Finished",
                RaceState.TimeLimit => "Time limit",
                RaceState.Fell => "Off course",
                _ => "—"
            };
            time.text = result.HasValue ? $"{result.Value.Time:0.00} s" : "—";
            distance.text = result.HasValue ? $"{result.Value.Distance:0.00} m" : "—";
        }
    }

    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Course[] courses;
    [SerializeField, Min(1f)] private float timeLimit = 30f;
    [SerializeField] private float fallHeight = -4f;
    [SerializeField] private GameObject courseChoices;
    [SerializeField] private Text heading;
    [SerializeField] private Text goal;
    [SerializeField] private Text status;
    [SerializeField] private RectTransform courseCard;
    [SerializeField] private RectTransform resultsPanel;
    [SerializeField] private ResultColumn latestColumn;
    [SerializeField] private ResultColumn previousColumn;

    private AssemblyPrototype assembly;
    private P1BasicDrive drive;
    private CourseResults[] results;
    private RaceState state;
    private int courseIndex;
    private float startX;
    private float elapsed;
    private float furthestDistance;
    private float courseCardHeight;

    private void Awake()
    {
        assembly = GetComponent<AssemblyPrototype>();
        drive = GetComponent<P1BasicDrive>();
        results = new CourseResults[courses.Length];
        if (courseCard != null)
        {
            courseCardHeight = courseCard.rect.height;
        }
    }

    private void OnEnable()
    {
        drive.MachineReset += BeginAttempt;
    }

    private void OnDisable()
    {
        drive.MachineReset -= BeginAttempt;
    }

    private void Start()
    {
        for (int i = 0; i < courses.Length; i++)
        {
            int index = i;
            courses[i].choice.onClick.AddListener(() => SelectCourse(index));
        }
        SelectCourse(0);
    }

    private void SelectCourse(int index)
    {
        if (assembly.IsDriving)
        {
            return;
        }

        courseIndex = index;
        startX = body.position.x;
        for (int i = 0; i < courses.Length; i++)
        {
            bool selected = i == courseIndex;
            courses[i].terrain.SetActive(selected);
            var choice = courses[i].choice;
            choice.targetGraphic.color = selected ? new Color32(163, 224, 208, 255) : new Color32(54, 75, 86, 255);
            choice.GetComponentInChildren<Text>().color = selected ? new Color32(15, 34, 39, 255) : Color.white;
        }

        state = RaceState.Ready;
        Refresh();
        RefreshResults();
    }

    private void BeginAttempt()
    {
        if (!assembly.IsDriving)
        {
            return;
        }

        startX = body.position.x;
        elapsed = 0f;
        furthestDistance = 0f;
        state = RaceState.Running;
        Refresh();
        RefreshResults();
    }

    private void Update()
    {
        bool editing = !assembly.IsDriving;
        if (courseChoices.activeSelf != editing)
        {
            courseChoices.SetActive(editing);
        }
        if (state != RaceState.Running)
        {
            return;
        }
        if (editing)
        {
            state = RaceState.Aborted;
            RefreshResults();
        }
        Refresh();
    }

    private void FixedUpdate()
    {
        if (state != RaceState.Running || !assembly.IsDriving)
        {
            return;
        }

        furthestDistance = Mathf.Max(furthestDistance, CurrentDistance());
        if (body.position.y < fallHeight)
        {
            EndAttempt(RaceState.Fell);
        }
        else if (body.position.x >= courses[courseIndex].finish.position.x)
        {
            EndAttempt(RaceState.Finished);
        }
        else if (elapsed >= timeLimit)
        {
            EndAttempt(RaceState.TimeLimit);
        }
        else
        {
            // The simulation step follows FixedUpdate; check its position on the next callback.
            elapsed = Mathf.Min(elapsed + Time.fixedDeltaTime, timeLimit);
        }
    }

    private void EndAttempt(RaceState outcome)
    {
        state = outcome;
        ref CourseResults courseResults = ref results[courseIndex];
        courseResults.Previous = courseResults.Latest;
        courseResults.Latest = new AttemptResult(outcome, elapsed, furthestDistance);
        assembly.StopAtCurrentPose();
        Refresh();
        RefreshResults();
    }

    private void Refresh()
    {
        Course course = courses[courseIndex];
        heading.text = course.terrain.name;
        float distance = course.finish.position.x - startX;
        goal.text = $"Finish at {distance:0} m   /   {timeLimit:0} s limit";
        status.text = state switch
        {
            RaceState.Running => $"{CurrentDistance():0.0} / {distance:0} m"
                + $"    ·    {Mathf.Max(0, Mathf.CeilToInt(timeLimit - elapsed))} s left",
            RaceState.Finished => "Finished",
            RaceState.TimeLimit => "Time limit reached",
            RaceState.Fell => "Fell off the course",
            RaceState.Aborted => "Race abandoned",
            _ => "Choose a course and start."
        };
    }

    private float CurrentDistance()
    {
        return Mathf.Clamp(body.position.x - startX, 0f, courses[courseIndex].finish.position.x - startX);
    }

    private void RefreshResults()
    {
        if (resultsPanel == null)
        {
            return;
        }

        CourseResults courseResults = results[courseIndex];
        bool show = state != RaceState.Running && courseResults.Latest.HasValue;
        resultsPanel.gameObject.SetActive(show);
        float extraHeight = show ? resultsPanel.rect.height : 0f;
        courseCard.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, courseCardHeight + extraHeight);
        if (show)
        {
            latestColumn.Show(courseResults.Latest);
            previousColumn.Show(courseResults.Previous);
        }
    }
}
