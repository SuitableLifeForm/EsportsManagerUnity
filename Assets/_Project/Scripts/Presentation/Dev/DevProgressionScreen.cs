using System;
using System.IO;
using System.Linq;
using System.Text;
using EsportsManager.Application.Bootstrap;
using EsportsManager.Application.Progression;
using EsportsManager.Domain.Generation;
using EsportsManager.Domain.Management;
using EsportsManager.Domain.Match;
using EsportsManager.Domain.Save;
using EsportsManager.Infrastructure.ContentLoading;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EsportsManager.Presentation.Dev
{
    public sealed class DevProgressionScreen : MonoBehaviour
    {
        [Header("Prototype inputs")]
        [SerializeField] private string competitionId = "prototype_league_01";
        [SerializeField] private int currentDay = 1;
        [SerializeField] private int baseSeed = 12345;
        [SerializeField] private int careerSeed = 12345;

        private SaveWorld world;
        private string latestAction;

        private Text competitionText;
        private Text standingsText;
        private Text latestActionText;

        private Button newCareerButton;
        private Button resolveNextRoundButton;

        private WorldProgressionService worldProgressionService;
        private CompetitionQueryService queryService;

        private void Awake()
        {
            queryService = new CompetitionQueryService();

            var seriesSimulator = new SeriesSimulator(
                draftAutoResolver: new DraftAutoResolver(new AiDraftPickService()),
                simulationInputBuilder: new GameSimulationInputBuilder(),
                matchSimulator: new MatchSimulator());

            var roundResolver = new CompetitionRoundResolver(seriesSimulator, new CompetitionResultApplier());
            var competitionProgression = new CompetitionProgressionService(
                queryService: queryService,
                roundResolver: roundResolver,
                standingsCalculator: new StandingsCalculator());

            worldProgressionService = new WorldProgressionService(competitionProgression);
        }

        private void Start()
        {
            BuildUiIfNeeded();
            Render();
        }

        private void BuildUiIfNeeded()
        {
            if (competitionText != null)
            {
                return;
            }

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.planeDistance = 1f;

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera", typeof(Camera));
                cam = camGo.GetComponent<Camera>();
                cam.tag = "MainCamera";
            }

            cam.transform.position = new Vector3(0, 0, -10f);
            cam.transform.rotation = Quaternion.identity;
            canvas.worldCamera = cam;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1200, 800);

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                _ = new GameObject("EventSystem",
                    typeof(UnityEngine.EventSystems.EventSystem),
                    typeof(InputSystemUIInputModule));
            }

            var root = CreatePanel(canvasGo.transform, "Root", new Color(0.08f, 0.08f, 0.08f, 0.9f));
            StretchToFull(root.GetComponent<RectTransform>(), padding: 20);

            newCareerButton = CreateButton(root.transform, "NewCareerButton", "New Career", new Vector2(140, 40));
            resolveNextRoundButton = CreateButton(root.transform, "ResolveNextRoundButton", "Resolve Next Round", new Vector2(220, 40));

            PositionTopLeft(newCareerButton.GetComponent<RectTransform>(), x: 0, y: 0);
            PositionTopLeft(resolveNextRoundButton.GetComponent<RectTransform>(), x: 160, y: 0);

            newCareerButton.onClick.AddListener(OnNewCareerClicked);
            resolveNextRoundButton.onClick.AddListener(OnResolveNextRoundClicked);

            competitionText = CreateText(root.transform, "CompetitionText", fontSize: 18);
            standingsText = CreateText(root.transform, "StandingsText", fontSize: 16);
            latestActionText = CreateText(root.transform, "LatestActionText", fontSize: 16);

            PositionTopLeft(competitionText.rectTransform, x: 0, y: 60, width: 560, height: 700);
            PositionTopLeft(standingsText.rectTransform, x: 580, y: 60, width: 600, height: 520);
            PositionTopLeft(latestActionText.rectTransform, x: 580, y: 600, width: 600, height: 160);

            competitionText.alignment = TextAnchor.UpperLeft;
            standingsText.alignment = TextAnchor.UpperLeft;
            latestActionText.alignment = TextAnchor.UpperLeft;

            competitionText.supportRichText = false;
            standingsText.supportRichText = false;
            latestActionText.supportRichText = false;

            // Keep everything on the UI layer if it exists.
            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0)
            {
                SetLayerRecursive(canvasGo, uiLayer);
            }
        }

        private void OnNewCareerClicked()
        {
            try
            {
                PrototypeContentSet content = LoadPrototypeSeedContent();
                var config = new NewCareerConfig("Dev Career", 2026, careerSeed);
                NewCareerBootstrapResult result = new NewCareerBootstrapper().Bootstrap(config, content);

                world = result.World;
                latestAction = result.ValidationResult.IsValid
                    ? "New career created (world valid)."
                    : "New career created (world validation errors):\n" + string.Join("\n", result.ValidationResult.Errors);

                // If the requested competition ID doesn't exist, fall back to first competition for this dev screen.
                if (world != null && !world.CompetitionsById.ContainsKey(competitionId) && world.Competitions.Count > 0)
                {
                    competitionId = world.Competitions[0].Id;
                }
            }
            catch (Exception ex)
            {
                latestAction = "New Career failed:\n" + ex;
            }

            Render();
        }

        private void OnResolveNextRoundClicked()
        {
            if (world == null)
            {
                latestAction = "No world loaded. Click 'New Career' first.";
                Render();
                return;
            }

            try
            {
                WorldProgressionResult result = worldProgressionService.ResolveNextCompetitionRoundAiOnly(
                    world,
                    competitionId: competitionId,
                    currentDay: currentDay,
                    baseSeed: baseSeed);

                world = result.UpdatedWorld;

                latestAction = result.ResolvedRoundNumber.HasValue
                    ? $"Resolved round {result.ResolvedRoundNumber.Value}. Finished: {result.IsCompetitionFinished}"
                    : $"No eligible round at/after day {currentDay}. Finished: {result.IsCompetitionFinished}";
            }
            catch (Exception ex)
            {
                latestAction = "Resolve Next Round failed:\n" + ex;
            }

            Render();
        }

        private void Render()
        {
            if (competitionText == null)
            {
                return;
            }

            if (world == null)
            {
                competitionText.text = "No world loaded.\n\nClick 'New Career' to bootstrap prototype content.";
                standingsText.text = "";
                latestActionText.text = latestAction ?? "";
                return;
            }

            if (!world.CompetitionsById.TryGetValue(competitionId, out CompetitionState competition))
            {
                competitionText.text = $"World loaded, but competition '{competitionId}' not found.";
                standingsText.text = "";
                latestActionText.text = latestAction ?? "";
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Competition: {competition.Name} ({competition.Id})");
            sb.AppendLine($"BestOf: {competition.BestOf}");
            sb.AppendLine($"CurrentDay (dev): {currentDay}");
            sb.AppendLine($"BaseSeed (dev): {baseSeed}");
            sb.AppendLine($"Participants: {competition.ParticipantOrganizationIds.Count}");
            sb.AppendLine();

            int totalSeries = 0;
            int resolvedSeries = 0;
            foreach (CompetitionRoundState round in competition.Schedule)
            foreach (CompetitionSeriesState series in round.Series)
            {
                totalSeries++;
                if (series.Resolved) resolvedSeries++;
            }

            sb.AppendLine($"Series resolved: {resolvedSeries}/{totalSeries}");
            sb.AppendLine();

            var next = queryService.GetNextScheduledSeries(competition, currentDay);
            if (next.HasValue)
            {
                sb.AppendLine("Next scheduled series:");
                sb.AppendLine($"- Round: {next.Value.round.RoundNumber}");
                sb.AppendLine($"- Day: {next.Value.series.ScheduledDay}");
                sb.AppendLine($"- {next.Value.series.OrganizationAId} vs {next.Value.series.OrganizationBId}");
            }
            else
            {
                sb.AppendLine("Next scheduled series: (none eligible)");
            }

            competitionText.text = sb.ToString();

            CompetitionStandings standings = new StandingsCalculator().Calculate(competition);
            standingsText.text = FormatStandings(standings);

            latestActionText.text = latestAction ?? "";
        }

        private static string FormatStandings(CompetitionStandings standings)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Standings (derived):");
            sb.AppendLine("Org | SW-SL | GW-GL | Diff");
            sb.AppendLine("--------------------------------");

            foreach (StandingEntry e in standings.Entries)
            {
                sb.AppendLine(
                    $"{e.OrganizationId} | {e.SeriesWins}-{e.SeriesLosses} | {e.GameWins}-{e.GameLosses} | {e.GameDifferential}");
            }

            return sb.ToString();
        }

        private static PrototypeContentSet LoadPrototypeSeedContent()
        {
            // Temporary dev loading approach:
            // - Reads the seed JSON files directly from the Assets folder using Application.dataPath.
            // - Prototype-safe for Editor/dev; not intended as final content pipeline.
            string root = UnityEngine.Application.dataPath;
            string basePath = Path.Combine(root, "_Project", "Data", "Authored", "PrototypeSeedData");

            string heroesJson = File.ReadAllText(Path.Combine(basePath, "heroes.json"));
            string playersJson = File.ReadAllText(Path.Combine(basePath, "players.json"));
            string organizationsJson = File.ReadAllText(Path.Combine(basePath, "organizations.json"));

            return new PrototypeContentLoader().LoadAll(heroesJson, playersJson, organizationsJson);
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, worldPositionStays: false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Text CreateText(Transform parent, string name, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, worldPositionStays: false);

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, worldPositionStays: false);

            var image = go.GetComponent<Image>();
            image.color = new Color(0.18f, 0.18f, 0.18f, 1f);

            var button = go.GetComponent<Button>();

            Text text = CreateText(go.transform, "Label", fontSize: 16);
            text.alignment = TextAnchor.MiddleCenter;
            text.text = label;
            StretchToFull(text.rectTransform, padding: 6);

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            return button;
        }

        private static void SetLayerRecursive(GameObject root, int layer)
        {
            if (root == null) return;

            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                if (child != null)
                {
                    SetLayerRecursive(child.gameObject, layer);
                }
            }
        }

        private static void StretchToFull(RectTransform rt, float padding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        private static void PositionTopLeft(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static void PositionTopLeft(RectTransform rt, float x, float y)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
        }
    }
}

