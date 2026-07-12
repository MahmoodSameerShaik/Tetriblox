using UnityEngine;
using UnityEngine.UI;

namespace Tetriblox.Presentation.Diagnostics
{
    /// <summary>
    /// Debug-only FPS/frame-time/memory overlay. Always built (cheap, and lets ForceVisible take
    /// effect the moment it's toggled) but hidden by default - only visible when explicitly
    /// force-shown via the admin panel, not just because the app happens to be running in the
    /// Editor or a development build.
    /// </summary>
    public class PerformanceMonitor : MonoBehaviour
    {
        public static PerformanceMonitor? Instance { get; private set; }

        /// <summary>Admin-panel hook: force the overlay on even in a non-development build.</summary>
        public static bool ForceVisible;

        public readonly PerformanceStatistics Statistics = new();

        private Text? _displayText;
        private float _lowestFps = float.MaxValue;
        private float _sampleTimer;

        public static PerformanceMonitor GetOrCreate()
        {
            if (Instance != null) return Instance;
            GameObject obj = new GameObject("PerformanceMonitor");
            DontDestroyOnLoad(obj);
            return obj.AddComponent<PerformanceMonitor>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildOverlay();
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            if (_displayText != null)
            {
                _displayText.transform.parent.gameObject.SetActive(ForceVisible);
            }
        }

        private void BuildOverlay()
        {
            GameObject canvasObj = new GameObject("PerformanceMonitorCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10000;

            GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(canvasObj.transform, false);
            _displayText = textObj.GetComponent<Text>();
            _displayText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _displayText.fontSize = 20;
            _displayText.color = Color.green;
            _displayText.alignment = TextAnchor.UpperLeft;
            _displayText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _displayText.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform rt = textObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(16, -16);
            rt.sizeDelta = new Vector2(520, 220);
        }

        private void Update()
        {
            ApplyVisibility();

            float frameTime = Time.unscaledDeltaTime;
            float fps = frameTime > 0f ? 1f / frameTime : 0f;
            if (fps > 0f && fps < _lowestFps) _lowestFps = fps;

            long currentMemory = System.GC.GetTotalMemory(false);
            Statistics.RecordFrame(frameTime, currentMemory);

            if (_displayText == null || !_displayText.gameObject.activeInHierarchy) return;

            _sampleTimer += frameTime;
            if (_sampleTimer >= 0.5f)
            {
                _sampleTimer = 0f;
                _displayText.text = BuildDisplayString(fps);
            }
        }

        private string BuildDisplayString(float currentFps)
        {
            float memoryMb = Statistics.CurrentMemoryBytes / (1024f * 1024f);
            float peakMemoryMb = Statistics.PeakMemoryBytes / (1024f * 1024f);
            float avgFps = Statistics.AverageFrameTimeMs > 0f ? 1000f / Statistics.AverageFrameTimeMs : 0f;

            TryGetFrameTiming(out float cpuMs, out float gpuMs);
            string cpuTimeStr = cpuMs > 0f ? $"{cpuMs:0.00} ms" : "N/A";
            string gpuTimeStr = gpuMs > 0f ? $"{gpuMs:0.00} ms" : "N/A";

            return
                $"FPS: {currentFps:0}  (avg {avgFps:0} / low {_lowestFps:0})\n" +
                $"Frame Time: {Statistics.AverageFrameTimeMs:0.00} ms\n" +
                $"CPU Time: {cpuTimeStr}   GPU Time: {gpuTimeStr}\n" +
                $"Memory: {memoryMb:0.0} MB  (peak {peakMemoryMb:0.0} MB)\n" +
                $"Draw Calls: {GetDrawCallsString()}\n" +
                $"Total Frames: {Statistics.TotalFrames}";
        }

        private static void TryGetFrameTiming(out float cpuMs, out float gpuMs)
        {
            cpuMs = 0f;
            gpuMs = 0f;
            try
            {
                FrameTimingManager.CaptureFrameTimings();
                var timings = new FrameTiming[1];
                uint count = FrameTimingManager.GetLatestTimings(1, timings);
                if (count > 0)
                {
                    cpuMs = (float)timings[0].cpuFrameTime;
                    gpuMs = (float)timings[0].gpuFrameTime;
                }
            }
            catch
            {
                // FrameTimingManager isn't supported on every platform/GPU - report N/A rather
                // than a fabricated number.
            }
        }

        private static string GetDrawCallsString()
        {
            // No stable public runtime API reports live draw-call counts outside the Editor's own
            // Profiler window - reporting a real number here would mean depending on an
            // Editor-only, historically unreliable stats API. Honest N/A instead of a fabricated
            // or unreliable value; use Window > Analysis > Profiler for real draw-call counts.
            return "N/A (see Profiler window)";
        }
    }
}
