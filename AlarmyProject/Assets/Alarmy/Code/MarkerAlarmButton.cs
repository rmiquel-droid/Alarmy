using System.Collections.Generic;
using System.Linq;
using KSP.Game;
using KSP.Map;
using KSP.Sim.impl;
using KSP.Sim.Maneuver;
using UitkForKsp2.API;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alarmy
{
    // While the mouse is over a map marker (apoapsis, periapsis, nodes, SOI changes) or a maneuver node icon, a small
    // clock icon appears beside it. Clicking the icon opens Create Alarm for that event. The game has no hover or
    // click event for these, so this watches the mouse and checks which one is under it.
    public class MarkerAlarmButton
    {
        private const float IconSize = 26f;
        private static readonly HashSet<string> Supported = new HashSet<string> { "ApMarker", "PeMarker", "AnDnMarker", "EnterSOIMarker", "ExitSOIMarker" };

        private Map3DOrbitalMarker[] _markers = new Map3DOrbitalMarker[0];
        private MapManeuverGizmo[] _gizmos = new MapManeuverGizmo[0];
        private float _nextScan;
        private Component _target; // a Map3DOrbitalMarker or a MapManeuverGizmo
        private Rect _iconScreenRect; // screen pixels, y up
        private float _hideAt;
        private bool _visible;
        private GameObject _window;
        private VisualElement _root;

        // Called every frame by the ticker.
        public void Update()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current; // full name: a game namespace has its own Mouse type
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();

            if (Time.unscaledTime >= _nextScan)
            {
                _markers = Object.FindObjectsByType<Map3DOrbitalMarker>();
                _gizmos = Object.FindObjectsByType<MapManeuverGizmo>();
                _nextScan = Time.unscaledTime + 0.25f;
            }

            bool overIcon = _visible && _target != null && _iconScreenRect.Contains(position);
            Component hovered = overIcon ? _target : FindHovered(position);

            if (hovered != null)
            {
                _hideAt = Time.unscaledTime + 0.25f; // a short grace period so the mouse can travel from the label to the icon
                Place(hovered); // every frame, so the icon follows the label
            }
            else if (_visible && (_target == null || Time.unscaledTime > _hideAt)) Hide();
        }

        public void Dispose()
        {
            if (_window != null) Object.Destroy(_window);
            _window = null;
        }

        private Component FindHovered(Vector2 mouse)
        {
            foreach (var marker in _markers)
            {
                if (marker == null || !marker.IsDisplayed) continue;
                var rect = marker.ActiveRectTransform;
                if (rect == null || !rect.gameObject.activeInHierarchy) continue;
                if (marker.OrbitMarker == null || !Supported.Contains(marker.OrbitMarker.GetType().Name)) continue;
                if (TargetRect(marker, marker == _target && _visible).Contains(mouse)) return marker;
            }

            foreach (var gizmo in _gizmos)
            {
                if (gizmo == null || !gizmo.isActiveAndEnabled || !IsCollapsed(gizmo)) continue;
                if (TargetRect(gizmo, false).Contains(mouse)) return gizmo;
            }
            return null;
        }

        // The icon makes no sense while the player is dragging the node or has its handles open.
        private static bool IsCollapsed(MapManeuverGizmo gizmo)
        {
            var state = gizmo.GetCurrentState();
            return state == ManeuverGizmoState.CollapsedIcon || state == ManeuverGizmoState.CollapsedMenu;
        }

        private static readonly Vector3[] Corners = new Vector3[4];
        private static readonly List<RectTransform> Children = new List<RectTransform>();

        // The label in screen pixels (y up). A marker has a small Collapsed panel and a wide Expanded one, and the
        // game reports only one as active. wholeMarker = true measures both, which is the wide label you see on hover.
        private static Rect TargetRect(Component target, bool wholeMarker)
        {
            if (target is Map3DOrbitalMarker marker)
            {
                var rect = marker.ActiveRectTransform;
                if (wholeMarker && rect.parent is RectTransform panels) rect = panels;
                return ScreenRect(rect);
            }

            // A maneuver node's small 2D icon: its idle and menu views are canvas groups, only one is visible.
            // Each view is much larger than the icon you see, so only its small "Center" element is measured.
            var collapsed = ((MapManeuverGizmo)target).GetComponentInChildren<MapManeuverGizmo2DCollapsed>();
            if (collapsed == null) return new Rect();
            Rect icon = Union(CenterRect(collapsed.Idle.transform), CenterRect(collapsed.Menu.transform));
            return icon.width <= 0f ? new Rect() : Rect.MinMaxRect(icon.xMin - 8, icon.yMin - 8, icon.xMax + 8, icon.yMax + 8);
        }

        private static Rect CenterRect(Transform view) => ScreenRect(view.Find("Center") as RectTransform);

        private static Rect Union(Rect a, Rect b)
        {
            if (a.width <= 0f) return b;
            if (b.width <= 0f) return a;
            return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        }

        // The area covered by a panel and its visible children, in screen pixels (y up).
        private static Rect ScreenRect(RectTransform root)
        {
            if (root == null || !root.gameObject.activeInHierarchy) return new Rect();

            var canvas = root.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);

            root.GetComponentsInChildren(false, Children); // includes the panel itself; inactive children are skipped
            foreach (var child in Children)
            {
                if (child.rect.width <= 0f || child.rect.height <= 0f) continue;
                child.GetWorldCorners(Corners);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 p = RectTransformUtility.WorldToScreenPoint(camera, Corners[i]);
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
            }
            return max.x < min.x ? new Rect() : Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void Place(Component target)
        {
            EnsureWindow();
            if (_root.panel == null) return; // the window is not attached yet; try again next frame

            Rect labelRect = TargetRect(target, true);
            if (labelRect.width <= 0f) return;

            float x = labelRect.xMax + 2;
            if (x + IconSize > Screen.width) x = labelRect.xMin - 2 - IconSize; // no room on the right
            float top = labelRect.yMax; // top edge, y up

            _iconScreenRect = new Rect(x, top - IconSize, IconSize, IconSize);
            Vector2 panelPoint = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(x, Screen.height - top));
            _root.style.left = panelPoint.x;
            _root.style.top = panelPoint.y;
            _root.style.display = DisplayStyle.Flex;

            _target = target;
            _visible = true;
        }

        private void Hide()
        {
            if (_root != null) _root.style.display = DisplayStyle.None;
            _visible = false;
            _target = null;
        }

        private void EnsureWindow()
        {
            if (_window != null) return;

            _root = new VisualElement();
            _root.style.position = Position.Absolute;
            _root.style.width = IconSize;
            _root.style.height = IconSize;
            _root.style.display = DisplayStyle.None;

            var button = new Button(OnClick) { tooltip = "Create alarm" };
            button.style.width = IconSize;
            button.style.height = IconSize;
            button.style.paddingLeft = button.style.paddingRight = button.style.paddingTop = button.style.paddingBottom = 0;
            button.style.marginLeft = button.style.marginRight = button.style.marginTop = button.style.marginBottom = 0;
            button.style.backgroundColor = new Color(0.1f, 0.12f, 0.16f, 0.95f);
            button.style.backgroundImage = new StyleBackground(ClockIcon.Create());
            _root.Add(button);

            var options = WindowOptions.Default;
            options.WindowId = "Alarmy_MarkerButton";
            options.IsHidingEnabled = false;
            var move = MoveOptions.Default;
            move.IsMovingEnabled = false;
            options.MoveOptions = move;
            _window = Window.Create(options, _root).gameObject;
        }

        private void OnClick()
        {
            var game = GameManager.Instance?.Game;
            var target = _target;
            Hide();
            if (game?.UniverseModel == null || target == null) return;

            var alarm = target is Map3DOrbitalMarker marker ? AlarmFromMarker(game, marker) : AlarmFromGizmo(game, (MapManeuverGizmo)target);
            if (alarm != null) AlarmEditorWindow.Open(null, alarm);
            else AlarmyPlugin.Log.LogWarning("Alarmy: could not make an alarm from " + target.name);
        }

        private static Alarm AlarmFromGizmo(GameInstance game, MapManeuverGizmo gizmo)
        {
            var vessel = game.ViewController?.GetActiveSimVessel(true);
            var plan = vessel?.SimulationObject?.ManeuverPlan;
            if (plan == null) return null;

            // The gizmo's own id does not equal its node's id (seen in the log), so the node is found in steps:
            // by id if they do match, else the only node there is, else by order (gizmo creation order = node order).
            var nodes = plan.GetNodes().ToList();
            string id = gizmo.DataID.ToString().Replace("-", "").ToLowerInvariant();
            ManeuverNodeData chosen = nodes.FirstOrDefault(n => n.NodeID.ToString("N") == id);
            string how = "same id";

            if (chosen == null && nodes.Count == 1)
            {
                chosen = nodes[0];
                how = "only node";
            }
            else if (chosen == null)
            {
                var gizmos = Object.FindObjectsByType<MapManeuverGizmo>().OrderBy(g => g.transform.GetSiblingIndex()).ToList();
                int index = gizmos.IndexOf(gizmo);
                if (gizmos.Count == nodes.Count && index >= 0) chosen = nodes[index];
                how = "by order (" + (index + 1) + " of " + nodes.Count + ")";
            }

            AlarmyPlugin.Log.LogInfo("Alarmy: maneuver gizmo matched to its node: " + (chosen != null ? how : "no match"));
            if (chosen == null) return null;

            return new Alarm
            {
                Type = AlarmType.Maneuver,
                Title = vessel.DisplayName + ": maneuver",
                EventUT = chosen.Time,
                NodeId = chosen.NodeID.ToString("N"),
                MarginSeconds = 60,
                VesselId = vessel.GlobalId.Guid.ToString("N")
            };
        }

        private static Alarm AlarmFromMarker(GameInstance game, Map3DOrbitalMarker marker)
        {
            var orbitMarker = marker.OrbitMarker;
            if (orbitMarker == null) return null;

            var vessel = game.UniverseModel.FindVesselComponent(marker.AssociatedObjectID)
                         ?? game.ViewController?.GetActiveSimVessel(true);
            if (vessel == null) return null;

            AlarmType type;
            switch (orbitMarker.GetType().Name)
            {
                case "ApMarker": type = AlarmType.Apoapsis; break;
                case "PeMarker": type = AlarmType.Periapsis; break;
                case "EnterSOIMarker":
                case "ExitSOIMarker": type = AlarmType.SoiChange; break;
                case "AnDnMarker": type = NearerNode(vessel, game.UniverseModel.UniverseTime, orbitMarker.UniversalTime); break;
                default: return null;
            }

            return new Alarm
            {
                Type = type,
                Title = vessel.DisplayName + ": " + EventTimes.Name(type).ToLower(),
                EventUT = orbitMarker.UniversalTime,
                MarginSeconds = 60,
                VesselId = vessel.GlobalId.Guid.ToString("N")
            };
        }

        // The game draws ascending and descending nodes with one marker class, so pick whichever our own calculation matches.
        private static AlarmType NearerNode(VesselComponent vessel, double now, double markerUT)
        {
            EventTimes.TryGet(AlarmType.AscendingNode, vessel, now, null, out double an);
            EventTimes.TryGet(AlarmType.DescendingNode, vessel, now, null, out double dn);
            return System.Math.Abs(an - markerUT) <= System.Math.Abs(dn - markerUT) ? AlarmType.AscendingNode : AlarmType.DescendingNode;
        }
    }
}
