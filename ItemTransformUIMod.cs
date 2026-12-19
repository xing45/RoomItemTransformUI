using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppProject.HomeScene.RoomScene;
using MelonLoader;
using ModSettingsHub.Api;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[assembly: MelonInfo(typeof(RoomItemTransformUI.ItemTransformUIMod), "RoomItemTransformUI", "1.6.10-d1", "XingMang")]
[assembly: MelonGame("gogh Japan", "gogh")]

namespace RoomItemTransformUI;

public class ItemTransformUIMod : MelonMod
{
	private sealed class FlowItem
	{
		public RectTransform Rt;

		public float W;

		public RectTransform Rt2;

		public float W2;

		public int Group;

		public Dropdown Drop;
	}

	private sealed class Dropdown
	{
		public GameObject Root;

		public RectTransform RootRt;

		public Text Label;

		public GameObject Popup;

		public RectTransform PopupRt;

		public RectTransform Content;

		public float TopY;

		public float Right;

		public float ContentH;

		public float ViewH;

		public float Scroll;

		public readonly List<Button> Rows = new List<Button>();

		public readonly List<RectTransform> RowRts = new List<RectTransform>();

		public readonly List<Text> RowTexts = new List<Text>();

		public readonly List<Image> RowBgs = new List<Image>();

		public Action<int> OnPick;

		public int Count;
	}

	private const string HandlerTypeName = "RoomItemObjectHandler";

	private static readonly bool WritingEnabled = true;

	private static readonly string[] RowLabels = new string[4] { "位置 X", "位置 Y", "位置 Z", "旋转 Y" };

	private float _step = 0.1f;

	private InputField _stepInput;

	private InputField _zoneStepInput;

	private static readonly string[] ZoneLabelsTransform = new string[6] { "位置 X", "位置 Y", "位置 Z", "缩放 X", "缩放 Y", "缩放 Z" };

	private static readonly Color ColPanel = new Color(0.055f, 0.086f, 0.125f, 0.97f);

	private static readonly Color ColOutline = new Color(0.16f, 0.22f, 0.29f, 0.95f);

	private static readonly Color ColField = new Color(0.075f, 0.11f, 0.15f, 1f);

	private static readonly Color ColButton = new Color(0.11f, 0.16f, 0.21f, 1f);

	private static readonly Color ColAccent = new Color(0.23f, 0.55f, 0.86f, 1f);

	private static readonly Color ColLabel = new Color(0.68f, 0.75f, 0.83f, 1f);

	private Type _handlerType;

	private GameObject _root;

	private GameObject _panel;

	private Text _title;

	private Text _sub;

	private Font _font;

	private readonly InputField[] _inputs = new InputField[4];

	private bool _enabled;

	private static DateTime _lastToggle = DateTime.MinValue;

	private static bool _quiet = true;

	private static DateTime _lastLockLog = DateTime.MinValue;

	private Component _target;

	private object _targetData;

	private Vector3 _initialPos;

	private float _initialRot;

	private int _frames;

	private int _diag = 400;

	private static ItemTransformUIMod _self;

	private HarmonyLib.Harmony _harmony;

	private bool _hooked;

	private int _hookLog;

	private bool _dragging;

	private bool _showZone;

	private Button _showZoneButton;

	private GameObject _zoneVisualGo;

	private Vector3 _lastPointer;

	private RectTransform _panelRt;

	private RectTransform _titleRt;

	private MelonPreferences_Category _prefs;

	private MelonPreferences_Entry<bool> _prefVerboseDiag;

	private MelonPreferences_Entry<bool> _prefOn;

	private MelonPreferences_Entry<float> _prefX;

	private MelonPreferences_Entry<float> _prefY;

	private static Sprite _roundSprite;

	private const int ModeItem = 0;

	private const int ModeZone = 1;

	private int _mode;

	private Type _zoneType;

	private GameObject _itemGroup;

	private GameObject _zoneGroup;

	private RectTransform _outlineRt;

	private RectTransform _bodyRt;

	private readonly Slider[] _itemSliders = new Slider[4];

	private InputField _scaleInput;

	private Slider _scaleSlider;

	private Button _scaleMinus;

	private Button _scalePlus;

	private bool _scaleDragging;

	private float _scaleDragValue = 1f;

	private float _scaleMin = 0.5f;

	private float _scaleMax = 2f;

	private float _scaleDefault = 1f;

	private float _scaleStep = 0.05f;

	private float _scaleOfficialMin = 0.5f;

	private float _scaleOfficialMax = 2f;

	private bool _scaleApiReady;

	private bool _scalePatchTried;

	private bool _scaleClampPatched;

	private Type _scaleConstType;

	private Type _scaleMapType;

	private MethodInfo _scaleClampMethod;

	private MethodInfo _scaleIsScalableMethod;

	private MethodInfo _scaleToScaleMethod;

	private MethodInfo _scaleToSliderMethod;

	private bool _scaleAvailable;
	private bool _scaleInteractable;

	private bool _scaleWarned;

	private IntPtr _scaleDiagPtr;

	private float _initialScale = 1f;

	private float _copiedScale = 1f;

	private bool _hasCopiedScale;

	private readonly Slider[] _zoneSliders = new Slider[6];

	private bool _suppressSlider;

	private Slider _activeSlider;

	private int _dragAxis;

	private bool _dragWasZone;

	private const float SliderSpan = 30f;

	private readonly Button[] _modeButtons = new Button[2];

	private readonly Dictionary<Button, Image> _buttonImgs = new Dictionary<Button, Image>();

	private readonly InputField[] _zoneInputs = new InputField[6];

	private readonly Text[] _zoneLabelTexts = new Text[6];

	private int _loggedMode = -1;

	private int _visualKey = -999;

	private InputField _focusField;

	private bool _fieldEdited;

	private Vector3 _zoneInitPos;

	private Vector3 _zoneInitScale;

	private readonly List<Component> _zones = new List<Component>();

	private readonly List<string> _zoneOwners = new List<string>();

	private readonly Dictionary<Slider, RectTransform> _sliderFills = new Dictionary<Slider, RectTransform>();

	private IntPtr _collectedFor;

	private Component _zoneTarget;

	private int _zoneIndex;

	private Vector3 _zoneInitCenter;

	private Vector3 _zoneInitSize;

	private Dropdown _zonePick;

	private Dropdown _zoneTypePick;

	private Dropdown _itemPick;

	private Dropdown _itemPickItem;

	private readonly List<Component> _itemPickList = new List<Component>();

	private readonly List<FlowItem> _itemFlow = new List<FlowItem>();

	private readonly List<FlowItem> _zoneFlow = new List<FlowItem>();

	private bool _allowSelectOverPanel;

	private bool _hasCopiedPos;

	private Vector3 _copiedPos;

	private object _nameGetter;

	private Type _nameGetterType;

	private readonly Dictionary<int, string> _nameCache = new Dictionary<int, string>();

	private Dropdown _openDropdown;

	private readonly List<Dropdown> _dropdowns = new List<Dropdown>();

	private int _suppressSelectFrame = -1000;

	private static readonly RoomItemPutType[] PutTypes = (RoomItemPutType[])Enum.GetValues(typeof(RoomItemPutType));

	private static readonly RoomItemPutType[] PutTypeFaces = new RoomItemPutType[3]
	{
		RoomItemPutType.Floor,
		RoomItemPutType.Wall,
		RoomItemPutType.Ceiling
	};

	private static readonly Dictionary<string, RoomItemPutType> _putTypeOverrides = new Dictionary<string, RoomItemPutType>();

	private static readonly Dictionary<string, RoomItemPutType> _putTypeOriginals = new Dictionary<string, RoomItemPutType>();

	private Text _putTypeText;

	private bool _putTypeHooked;

	private bool _cameraHooked;

	private DateTime _nextCameraHookTry = DateTime.MinValue;

	private bool _dragHooked;

	private int _dragBlocked;

	private DateTime _nextDragHookTry = DateTime.MinValue;

	private DateTime _nextSelHookTry = DateTime.MinValue;

	private IntPtr _gizmoDragTargetPtr;

	private MelonPreferences_Entry<float> _prefItemW;

	private MelonPreferences_Entry<float> _prefItemH;

	private MelonPreferences_Entry<float> _prefZoneW;

	private MelonPreferences_Entry<float> _prefZoneH;

	private MelonPreferences_Entry<float> _prefScaleMin;

	private MelonPreferences_Entry<float> _prefScaleMax;

	private MelonPreferences_Entry<float> _prefRotateSpeedMax;

	private InputField _rotateSpeedInput;

	private object _rotateSpeedView;

	private Slider _rotateSpeedSlider;

	private bool _rotateSpeedPatched;

	private float _rotateSpeedNextTry;

	private bool _rotateLogOnce;

	private readonly float[] _modeW = new float[2] { 420f, 420f };

	private readonly float[] _modeH = new float[2] { 426f, 396f };

	private float _panelW = 420f;

	private float _panelH = 396f;

	private int _resizeFlags;

	private Vector2 _resizeStartPointer;

	private float _resizeStartW = 420f;

	private float _resizeStartH = 396f;

	private Vector2 _resizeStartAnchor;

	private const float MinPanelW = 420f;

	private const float MinPanelHItem = 426f;

	private const float MinPanelHZone = 396f;

	private bool _gizmoMode;

	private int _gizmoAxis = -1;

	private int _gizmoActiveAxis = -1;

	private GameObject _gizmoBlocker;

	private GameObject _gizmoRoot;

	private readonly Image[] _gizmoLine = new Image[3];

	private readonly Image[] _gizmoDot = new Image[3];

	private bool _gizmoDragging;

	private Vector3 _gizmoStartPos;

	private float _gizmoRot;

	private Vector2 _gizmoStartMouse;

	private Vector2 _gizmoScreenDir;

	private float _gizmoScreenLen = 1f;

	private float _gizmoWorldLen = 0.5f;

	private Collider _gizmoCollider;

	private bool _gizmoColliderWasEnabled;

	private IntPtr _gizmoTargetPtr;

	private int _gizmoDragAxis = -1;

	private MelonPreferences_Entry<bool> _prefQuiet;

	private MelonPreferences_Entry<bool> _prefAllAxes;

	private MelonPreferences_Entry<float> _prefMode;

	private MelonPreferences_Entry<float> _prefDragScale;

	private MelonPreferences_Entry<float> _prefWheelStep;

	private int _gizmoRuntimeMode = -1;

	private static readonly HotkeySpec HkToggle = new HotkeySpec("toggle", "开/关家具调整面板", KeyCode.F5);

	private static readonly HotkeySpec HkGizmo = new HotkeySpec("gizmo", "精调模式（鼠标移到家具上显示轴）", KeyCode.G, HotkeyMods.Ctrl);

	private static readonly HotkeySpec HkAxisX = new HotkeySpec("axisX", "精调：只沿 X 轴移动", KeyCode.X);

	private static readonly HotkeySpec HkAxisY = new HotkeySpec("axisY", "精调：只沿 Y 轴移动", KeyCode.Y);

	private static readonly HotkeySpec HkAxisZ = new HotkeySpec("axisZ", "精调：只沿 Z 轴移动", KeyCode.Z);

	private static readonly HotkeySpec HkMode = new HotkeySpec("gizmoMode", "切换精调移动方式（拖拽/滚轮/两者）", KeyCode.M);

	private static readonly HotkeySpec HkHide = new HotkeySpec("hidePanel", "隐藏/显示面板（精调时让视野）", KeyCode.H);

	private const float GizmoPixels = 90f;

	private GameObject _ringClone;

	private Quaternion _ringCloneRot;

	private DateTime _nextGizmoApply = DateTime.MinValue;

	private DateTime _nextGizmoUi = DateTime.MinValue;

	private float _gizmoEdgePx;

	private float _gizmoEdgeSign;

	private float _gizmoLastPx;

	private Vector3 _gizmoLastPos;

	private GameObject _boxRoot;

	private readonly Image[] _boxLine = new Image[12];

	private static bool _boxLogged;

	private Transform _ringMove;

	private Transform _ringRot;

	private Quaternion _ringMoveRot;

	private Vector3 _ringMoveScale;

	private bool _ringMoveWasActive;

	private Quaternion _ringRotRot;

	private bool _ringsCaptured;

	private GameObject _ringUiRoot;

	private readonly Image[] _ringDash = new Image[36];

	private const int RingDashes = 36;

	private static readonly int[,] BoxEdges = new int[12, 2]
	{
		{ 0, 1 },
		{ 1, 2 },
		{ 2, 3 },
		{ 3, 0 },
		{ 4, 5 },
		{ 5, 6 },
		{ 6, 7 },
		{ 7, 4 },
		{ 0, 4 },
		{ 1, 5 },
		{ 2, 6 },
		{ 3, 7 }
	};

	private static List<Camera> _cameraCache;

	private static float _cameraCacheAt = -10f;

	private static readonly HashSet<string> _selPatched = new HashSet<string>();

	private int _selScans;

	private static void LogMsg(string msg)
	{
		try
		{
			if (!_quiet)
			{
				MelonLogger.Msg(msg);
			}
		}
		catch
		{
		}
	}

	public override void OnInitializeMelon()
	{
		_self = this;
		try
		{
			HotkeyStore.Register(new SimpleHotkeys("RoomItemTransformUI", false, HkToggle, HkGizmo, HkAxisX, HkAxisY, HkAxisZ, HkMode, HkHide));
		}
		catch
		{
		}
		try
		{
			_prefs = MelonPreferences.CreateCategory("RoomItemTransformUI");
			_prefX = _prefs.CreateEntry("PanelX", -16f, "Panel X", "Panel offset from the top-right corner (pixels, negative = left).");
			_prefY = _prefs.CreateEntry("PanelY", -16f, "Panel Y", "Panel offset from the top-right corner (pixels, negative = down).");
			_prefVerboseDiag = _prefs.CreateEntry("VerboseLog", default_value: false, "VerboseLog", "Print per-click / selection diagnostics. Noisy - only for debugging.");
			_prefOn = _prefs.CreateEntry("Enabled", default_value: false, "Enabled", "Keep the transform UI enabled across restarts (toggled by the hotkey).");
			_enabled = false;
			_prefQuiet = _prefs.CreateEntry("QuietLog", default_value: true, "安静模式（关闭信息日志）", "开 = 不输出 mod 的信息日志（保留警告/错误）；关 = 输出调试信息。");
			try
			{
				_quiet = _prefQuiet.Value;
			}
			catch
			{
			}
			_prefAllAxes = _prefs.CreateEntry("GizmoAllAxes", default_value: true, "精调：显示全部三轴", "开 = 三根轴一直显示；关 = 只显示鼠标靠近 / 快捷键锁定的那一根。");
			_prefMode = _prefs.CreateEntry("GizmoMoveMode", 0f, "精调：移动方式（0 拖拽 / 1 滚轮 / 2 两者）", "0 = 按住左键沿轴拖动；1 = 在轴上滚滚轮，一格走一个步长；2 = 两种都开。游戏内按 M 键可临时切换，不会改这里的值。");
			_prefDragScale = _prefs.CreateEntry("GizmoDragScale", 0.3f, "精调：拖拽速度", "每个人手感不同，自己调：1 = 鼠标移动多少家具就移动多少；0.3 = 慢约 3 倍；0.1 = 很慢很稳。");
			_prefWheelStep = _prefs.CreateEntry("GizmoWheelStep", 0f, "精调：滚轮一格移动多少", "0 = 跟随面板上的步长（0.001 / 0.01 / 0.1 / 1）；填具体数值（如 0.01）= 固定每格 0.01。");
			_prefItemW = _prefs.CreateEntry("ItemW", 420f, "Item panel width", "Width of the 物品 page panel.");
			_prefItemH = _prefs.CreateEntry("ItemH", 426f, "Item panel height", "Height of the 物品 page panel.");
			_prefZoneW = _prefs.CreateEntry("ZoneW", 420f, "Zone panel width", "Width of the 放置区 page panel.");
			_prefZoneH = _prefs.CreateEntry("ZoneH", 396f, "Zone panel height", "Height of the 放置区 page panel.");
			_prefScaleMin = _prefs.CreateEntry("ScaleMin", 0.1f, "大小下限", "面板允许的最小缩放（官方 0.5；低于官方值只在本 mod 生效，存档仍写 Scale）。");
			_prefScaleMax = _prefs.CreateEntry("ScaleMax", 10f, "大小上限", "面板允许的最大缩放（官方 2；调大可以超过官方限制，超过后是否被游戏重载钳制需实测）。");
			_prefRotateSpeedMax = _prefs.CreateEntry("RotateSpeedMax", 2f, "旋转君速度上限", "把游戏原生「旋转君」速度滑杆的最大值改到该值（官方约 0.2）。");
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] prefs init failed: " + e.Message);
		}
		LogMsg("[ItemTransformUI] v1.6.10-d1 (XingMang) ready - F5 panel, H hide, Ctrl+G gizmo, X/Y/Z lock, M mode");
	}

	public override void OnUpdate()
	{
		try
		{
			_frames++;
			if (KeyPressedF10())
			{
				bool num = (DateTime.UtcNow - _lastToggle).TotalMilliseconds < 400.0;
				_lastToggle = DateTime.UtcNow;
				if (num)
				{
					return;
				}
				_enabled = !_enabled;
				if (_enabled)
				{
					if (_root == null)
					{
						EnsureUI();
					}
					if (_panel != null)
					{
						_panel.SetActive(value: true);
						UpdateTitle();
					}
				}
				else if (_panel != null)
				{
					CommitFocusedEdit();
					_panel.SetActive(value: false);
				}
				LogMsg("[ItemTransformUI] " + (_enabled ? "enabled (F5)" : "disabled (F5)"));
				if (!_enabled)
				{
					ExitGizmo();
					HideSelectionBox();
					HideSelectionRing();
				}
			}
			EnsureRotateSpeedPatch();
			UpdateRotateInput();
			if (!_enabled)
			{
				return;
			}
			TickGizmoKeys();
			TickGizmo();
			if (_gizmoMode && _target != null)
			{
				DrawSelectionRing(GizmoCamera());
			}
			else
			{
				HideSelectionRing();
			}
			if (_handlerType == null)
			{
				_handlerType = FindType("RoomItemObjectHandler");
				if (_handlerType == null)
				{
					if (_frames == 600)
					{
						MelonLogger.Warning("[ItemTransformUI] handler type not found after 600 frames");
					}
					return;
				}
				LogMsg("[ItemTransformUI] handler type: " + _handlerType.FullName);
			}
			if (_zoneType == null)
			{
				_zoneType = FindType("RoomPlaceZoneObjectInfo");
			}
			if (!_hooked)
			{
				_hooked = TryHook();
			}
			if (!_putTypeHooked)
			{
				_putTypeHooked = TryHookPutType();
			}
			if (!_dragHooked)
			{
				_dragHooked = TryHookGizmoDrag();
			}
			TryHookSelectionBlock();
			TryHookCameraInput();
			EnsureRotateSpeedPatch();
			UpdateRotateInput();
			if (_panel != null && _panel.activeSelf)
			{
				UpdateModeVisuals();
				if (_frames % 300 == 0)
				{
					Diag("state: mode=" + _mode + " item=" + (_itemGroup != null && _itemGroup.activeSelf) + " zone=" + (_zoneGroup != null && _zoneGroup.activeSelf) + " zones=" + _zones.Count + " idx=" + _zoneIndex);
				}
			}
			HandleFieldInput();
			HandleSliderRelease();
			HandleScaleRelease();
			HandleSliderStep();
			HandleResize();
			HandleDrag();
			HandleDropdownScroll();
			if (ClickPressed() && !PointerOverOwnPanel())
			{
				CommitFocusedEdit();
				ClearFieldFocus();
				CloseDropdowns();
			}
			HandleClick();
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] update error: " + e.Message);
		}
	}

	private static bool ClickPressed()
	{
		try
		{
			if (Mouse.current != null)
			{
				return Mouse.current.leftButton.wasPressedThisFrame;
			}
		}
		catch
		{
		}
		try
		{
			return Input.GetMouseButtonDown(0);
		}
		catch
		{
			return false;
		}
	}

	private static Vector3 PointerPos()
	{
		try
		{
			if (Mouse.current != null)
			{
				Vector2 v = Mouse.current.position.ReadValue();
				return new Vector3(v.x, v.y, 0f);
			}
		}
		catch
		{
		}
		try
		{
			return Input.mousePosition;
		}
		catch
		{
			return Vector3.zero;
		}
	}

	private static bool KeyPressedF10()
	{
		try
		{
			return HotkeyStore.Down("RoomItemTransformUI", HkToggle);
		}
		catch
		{
			return false;
		}
	}

	private static bool IsPointerOverUi()
	{
		try
		{
			EventSystem es = EventSystem.current;
			return es != null && es.IsPointerOverGameObject();
		}
		catch
		{
			return false;
		}
	}

	private static bool KeyDown(HotkeySpec spec)
	{
		try
		{
			return HotkeyStore.Down("RoomItemTransformUI", spec);
		}
		catch
		{
			return false;
		}
	}

	private static bool MouseHeld(int btn)
	{
		try
		{
			if (Mouse.current != null)
			{
				return (btn == 0) ? Mouse.current.leftButton.isPressed : Mouse.current.rightButton.isPressed;
			}
		}
		catch
		{
		}
		try
		{
			return Input.GetMouseButton(btn);
		}
		catch
		{
			return false;
		}
	}

	private void TickGizmoKeys()
	{
		try
		{
			if (!(FocusedField() != null))
			{
				if (KeyDown(HkGizmo))
				{
					ToggleGizmo(-1);
				}
				else if (KeyDown(HkAxisX))
				{
					ToggleGizmo(0);
				}
				else if (KeyDown(HkAxisY))
				{
					ToggleGizmo(1);
				}
				else if (KeyDown(HkAxisZ))
				{
					ToggleGizmo(2);
				}
				else if (KeyDown(HkMode))
				{
					CycleGizmoMode();
				}
				else if (KeyDown(HkHide))
				{
					TogglePanelVisible();
				}
				else if (_gizmoMode && Input.GetKeyDown(KeyCode.Escape))
				{
					ExitGizmo();
				}
			}
		}
		catch
		{
		}
	}

	private static string ModeName(int m)
	{
		return m switch
		{
			1 => "wheel", 
			0 => "drag", 
			_ => "both", 
		};
	}

	private int GizmoMode()
	{
		if (_gizmoRuntimeMode >= 0)
		{
			return _gizmoRuntimeMode;
		}
		try
		{
			if (_prefMode != null)
			{
				return Mathf.Clamp(Mathf.RoundToInt(_prefMode.Value), 0, 2);
			}
		}
		catch
		{
		}
		return 0;
	}

	private void CycleGizmoMode()
	{
		_gizmoRuntimeMode = (GizmoMode() + 1) % 3;
		LogMsg("[ItemTransformUI] gizmo move mode=" + ModeName(_gizmoRuntimeMode));
	}

	private void ToggleGizmo(int axis)
	{
		if (_target == null)
		{
			return;
		}
		if (axis < 0)
		{
			if (_gizmoMode)
			{
				ExitGizmo();
			}
			else
			{
				EnterGizmo(-1);
			}
		}
		else if (!_gizmoMode)
		{
			EnterGizmo(axis);
		}
		else
		{
			_gizmoAxis = ((_gizmoAxis == axis) ? (-1) : axis);
		}
	}

	private void EnterGizmo(int axis)
	{
		if (!(_root == null))
		{
			_gizmoMode = true;
			_gizmoAxis = axis;
			_gizmoDragging = false;
			ApplyGizmoTarget();
			EnsureGizmoUI();
			LogMsg("[ItemTransformUI] gizmo ON axis=" + axis + " mode=" + ModeName(GizmoMode()));
		}
	}

	private void ApplyGizmoTarget()
	{
		try
		{
			RestoreGizmoCollider();
			_gizmoTargetPtr = ((_target != null) ? Ptr(_target) : IntPtr.Zero);
			object bc = Prop(_target, "BoundingBoxCollider");
			_gizmoCollider = bc as Collider;
			if (_gizmoCollider != null)
			{
				_gizmoColliderWasEnabled = _gizmoCollider.enabled;
				_gizmoCollider.enabled = false;
			}
		}
		catch
		{
			_gizmoCollider = null;
		}
	}

	private void RestoreGizmoCollider()
	{
		try
		{
			if (_gizmoCollider != null)
			{
				_gizmoCollider.enabled = _gizmoColliderWasEnabled;
			}
		}
		catch
		{
		}
		_gizmoCollider = null;
		_gizmoTargetPtr = IntPtr.Zero;
	}

	private void ExitGizmo()
	{
		bool was = _gizmoMode;
		_gizmoMode = false;
		_gizmoAxis = -1;
		_gizmoActiveAxis = -1;
		_gizmoDragging = false;
		_ringsCaptured = false;
		try
		{
			if (_ringMove != null && !_ringMoveWasActive)
			{
				_ringMove.gameObject.SetActive(value: false);
			}
		}
		catch
		{
		}
		_ringMove = null;
		_ringRot = null;
		RestoreGizmoCollider();
		if (_gizmoRoot != null)
		{
			_gizmoRoot.SetActive(value: false);
		}
		if (_gizmoBlocker != null)
		{
			_gizmoBlocker.SetActive(value: false);
		}
		if (was)
		{
			LogMsg("[ItemTransformUI] gizmo OFF");
		}
	}

	private void EnsureGizmoUI()
	{
		if (_root == null)
		{
			return;
		}
		if (_gizmoBlocker == null)
		{
			_gizmoBlocker = new GameObject("RoomItemTransformUI_GizmoBlocker");
			_gizmoBlocker.transform.SetParent(_root.transform, worldPositionStays: false);
			RectTransform rectTransform = _gizmoBlocker.AddComponent<RectTransform>();
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.offsetMin = Vector2.zero;
			rectTransform.offsetMax = Vector2.zero;
			Image image = _gizmoBlocker.AddComponent<Image>();
			image.color = new Color(0f, 0f, 0f, 0f);
			image.raycastTarget = true;
			_gizmoBlocker.transform.SetAsFirstSibling();
		}
		if (_gizmoRoot == null)
		{
			_gizmoRoot = new GameObject("RoomItemTransformUI_Gizmo");
			_gizmoRoot.transform.SetParent(_root.transform, worldPositionStays: false);
			RectTransform rectTransform2 = _gizmoRoot.AddComponent<RectTransform>();
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = Vector2.one;
			rectTransform2.offsetMin = Vector2.zero;
			rectTransform2.offsetMax = Vector2.zero;
			for (int i = 0; i < 3; i++)
			{
				GameObject gameObject = new GameObject("axis" + i);
				gameObject.transform.SetParent(_gizmoRoot.transform, worldPositionStays: false);
				gameObject.AddComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
				Image li = gameObject.AddComponent<Image>();
				li.raycastTarget = false;
				li.color = AxisColor(i);
				_gizmoLine[i] = li;
				GameObject gameObject2 = new GameObject("tip" + i);
				gameObject2.transform.SetParent(_gizmoRoot.transform, worldPositionStays: false);
				gameObject2.AddComponent<RectTransform>().sizeDelta = new Vector2(9f, 9f);
				Image di = gameObject2.AddComponent<Image>();
				di.raycastTarget = false;
				di.color = AxisColor(i);
				_gizmoDot[i] = di;
			}
		}
		_gizmoBlocker.SetActive(value: true);
		_gizmoRoot.SetActive(value: true);
	}

	private static Color AxisColor(int i)
	{
		return i switch
		{
			0 => new Color(1f, 0.28f, 0.28f, 0.95f), 
			1 => new Color(0.36f, 1f, 0.36f, 0.95f), 
			_ => new Color(0.36f, 0.62f, 1f, 0.95f), 
		};
	}

	private Camera GizmoCamera()
	{
		try
		{
			List<Camera> cams = CandidateCameras();
			if (cams != null && cams.Count > 0)
			{
				return cams[0];
			}
		}
		catch
		{
		}
		return Camera.main;
	}

	private Vector3 AxisWorld(int i)
	{
		try
		{
			Transform parent = ((_target != null) ? _target.transform.parent : null);
			Vector3 localAxis = i switch
			{
				1 => Vector3.up, 
				0 => Vector3.right, 
				_ => Vector3.forward, 
			};
			return (parent != null) ? parent.TransformDirection(localAxis) : localAxis;
		}
		catch
		{
			return Vector3.right;
		}
	}

	private float AxisLength(Camera cam, Vector3 wp, int axis)
	{
		try
		{
			Vector3 a = cam.WorldToScreenPoint(wp);
			Vector3 b = cam.WorldToScreenPoint(wp + AxisWorld(axis));
			float pxPerMeter = new Vector2(b.x - a.x, b.y - a.y).magnitude;
			if (pxPerMeter < 1f)
			{
				return 0.3f;
			}
			return Mathf.Clamp(90f / pxPerMeter, 0.05f, 3f);
		}
		catch
		{
			return 0.3f;
		}
	}

	private bool PointerOverItem(Camera cam)
	{
		try
		{
			Collider col = Prop(_target, "BoundingBoxCollider") as Collider;
			if (col != null && col.enabled)
			{
				Ray r = cam.ScreenPointToRay(PointerPos());
				if (col.bounds.IntersectRay(r))
				{
					return true;
				}
			}
		}
		catch
		{
		}
		try
		{
			Vector3 sp = cam.WorldToScreenPoint(_target.transform.position);
			if (sp.z > 0f && Vector2.Distance(new Vector2(sp.x, sp.y), PointerPos()) < 90f)
			{
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private int NearestAxis(Camera cam, out float dist)
	{
		Vector2 j = PointerPos();
		Vector3 wp;
		try
		{
			wp = _target.transform.position;
		}
		catch
		{
			dist = 99999f;
			return -1;
		}
		int best = -1;
		dist = 99999f;
		for (int i = 0; i < 3; i++)
		{
			Vector3 a = cam.WorldToScreenPoint(wp);
			float alen = AxisLength(cam, wp, i);
			Vector3 b = cam.WorldToScreenPoint(wp + AxisWorld(i) * alen);
			if (!(a.z < 0f) && !(b.z < 0f))
			{
				float d = DistancePointSegment(j, new Vector2(a.x, a.y), new Vector2(b.x, b.y));
				if (d < dist)
				{
					dist = d;
					best = i;
				}
			}
		}
		return best;
	}

	private int ActiveAxis(Camera cam, bool itemHover)
	{
		if (_gizmoAxis >= 0)
		{
			return _gizmoAxis;
		}
		float d;
		int a = NearestAxis(cam, out d);
		if (a < 0)
		{
			return -1;
		}
		if (!(d <= 60f))
		{
			return -1;
		}
		return a;
	}

	private static float WheelDelta()
	{
		try
		{
			if (Mouse.current != null)
			{
				return Mouse.current.scroll.ReadValue().y;
			}
		}
		catch
		{
		}
		try
		{
			return Input.mouseScrollDelta.y;
		}
		catch
		{
			return 0f;
		}
	}

	private void NudgeAxis(int axis, int dir)
	{
		if (!(_target == null))
		{
			float step = ((_prefWheelStep != null && _prefWheelStep.Value > 0f) ? _prefWheelStep.Value : _step);
			if (!ReadData(out var pos, out var rot))
			{
				pos = _target.transform.localPosition;
				rot = _target.transform.localEulerAngles.y;
			}
			switch (axis)
			{
			case 0:
				pos.x += (float)dir * step;
				break;
			case 1:
				pos.y += (float)dir * step;
				break;
			default:
				pos.z += (float)dir * step;
				break;
			}
			WriteBack(pos, rot);
		}
	}

	private void TickGizmo()
	{
		if (!_gizmoMode)
		{
			return;
		}
		if (_target == null || !_enabled)
		{
			ExitGizmo();
			return;
		}
		try
		{
			if (_gizmoTargetPtr != IntPtr.Zero && Ptr(_target) != _gizmoTargetPtr)
			{
				ApplyGizmoTarget();
			}
		}
		catch
		{
		}
		Camera cam = GizmoCamera();
		if (cam == null)
		{
			return;
		}
		bool hoverItem = PointerOverItem(cam);
		int active = (_gizmoActiveAxis = (_gizmoDragging ? _gizmoDragAxis : ActiveAxis(cam, hoverItem)));
		DrawGizmo(cam, hoverItem, active);
		if (GizmoMode() == 1 || GizmoMode() == 2)
		{
			float nd;
			int na = NearestAxis(cam, out nd);
			bool near = _gizmoAxis >= 0 || (na >= 0 && nd <= 70f);
			if (!PointerOverOwnPanel() && near && active >= 0)
			{
				float w = WheelDelta();
				if (Mathf.Abs(w) > 0.01f)
				{
					NudgeAxis(active, (w > 0f) ? 1 : (-1));
				}
			}
		}
		bool dragOn = GizmoMode() == 0 || GizmoMode() == 2;
		if (_gizmoDragging)
		{
			if (!MouseHeld(0) || !dragOn)
			{
				_gizmoDragging = false;
				RefreshFromTarget();
				Diag("gizmo drag end");
			}
			else
			{
				UpdateGizmoDrag(cam);
			}
		}
		else if (dragOn && ClickPressed() && !PointerOverOwnPanel() && active >= 0)
		{
			BeginGizmoDrag(cam, active);
		}
	}

	private void DrawGizmo(Camera cam, bool hoverItem, int active)
	{
		bool show = true;
		bool all = _prefAllAxes == null || _prefAllAxes.Value;
		RectTransform canvasRt = ((_root != null) ? _root.GetComponent<RectTransform>() : null);
		Vector3 wp;
		try
		{
			wp = _target.transform.position;
		}
		catch
		{
			return;
		}
		for (int i = 0; i < 3; i++)
		{
			if (!show || (!all && i != active))
			{
				if (_gizmoLine[i] != null)
				{
					_gizmoLine[i].gameObject.SetActive(value: false);
				}
				if (_gizmoDot[i] != null)
				{
					_gizmoDot[i].gameObject.SetActive(value: false);
				}
				continue;
			}
			Vector3 sp0 = cam.WorldToScreenPoint(wp);
			float alen = AxisLength(cam, wp, i);
			Vector3 sp1 = cam.WorldToScreenPoint(wp + AxisWorld(i) * alen);
			Vector2 a;
			Vector2 b;
			if (sp0.z < 0f || sp1.z < 0f)
			{
				_gizmoLine[i].gameObject.SetActive(value: false);
				_gizmoDot[i].gameObject.SetActive(value: false);
			}
			else if (!(canvasRt == null) && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp0, null, out a) && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp1, null, out b))
			{
				bool hot = i == active;
				Color col = AxisColor(i);
				col.a = (hot ? 1f : 0.45f);
				_gizmoLine[i].color = col;
				_gizmoDot[i].color = col;
				Vector2 d = b - a;
				RectTransform rectTransform = _gizmoLine[i].rectTransform;
				rectTransform.anchoredPosition = a;
				rectTransform.sizeDelta = new Vector2(d.magnitude, hot ? 6f : 3f);
				rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * 57.29578f);
				_gizmoLine[i].gameObject.SetActive(value: true);
				_gizmoDot[i].rectTransform.sizeDelta = (hot ? new Vector2(12f, 12f) : new Vector2(7f, 7f));
				_gizmoDot[i].rectTransform.anchoredPosition = b;
				_gizmoDot[i].gameObject.SetActive(value: true);
			}
		}
	}

	private void EnsureBoxUI()
	{
		if (!(_root == null) && !(_boxRoot != null))
		{
			_boxRoot = new GameObject("RoomItemTransformUI_SelBox");
			_boxRoot.transform.SetParent(_root.transform, worldPositionStays: false);
			RectTransform rectTransform = _boxRoot.AddComponent<RectTransform>();
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.offsetMin = Vector2.zero;
			rectTransform.offsetMax = Vector2.zero;
			for (int i = 0; i < 12; i++)
			{
				GameObject gameObject = new GameObject("b" + i);
				gameObject.transform.SetParent(_boxRoot.transform, worldPositionStays: false);
				gameObject.AddComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
				Image img = gameObject.AddComponent<Image>();
				img.raycastTarget = false;
				img.color = new Color(1f, 0.86f, 0.2f, 0.85f);
				_boxLine[i] = img;
			}
		}
	}

	private void HideSelectionBox()
	{
		if (_boxRoot != null)
		{
			_boxRoot.SetActive(value: false);
		}
	}

	private bool TryGetTargetBounds(out Bounds bLocal)
	{
		bLocal = default(Bounds);
		bool any = false;
		int used = 0;
		int total = 0;
		try
		{
			Transform t2 = _target.transform;
			Bounds filter = default(Bounds);
			bool hasFilter = false;
			try
			{
				Collider col2 = Prop(_target, "BoundingBoxCollider") as Collider;
				if (col2 != null)
				{
					filter = col2.bounds;
					filter.Expand(0.5f);
					hasFilter = true;
				}
			}
			catch
			{
			}
			Renderer[] rs = _target.GetComponentsInChildren<Renderer>(includeInactive: true);
			total = ((rs != null) ? rs.Length : 0);
			for (int r = 0; rs != null && r < rs.Length; r++)
			{
				Renderer rd = rs[r];
				if (rd == null)
				{
					continue;
				}
				string tn = "";
				try
				{
					tn = rd.GetType().Name;
				}
				catch
				{
				}
				if (tn.Contains("Particle") || tn.Contains("Line") || tn.Contains("Trail"))
				{
					continue;
				}
				Bounds wb2;
				try
				{
					wb2 = rd.bounds;
				}
				catch
				{
					continue;
				}
				Vector3 c2 = wb2.center;
				Vector3 e2 = wb2.extents;
				if ((e2.x <= 0.0001f && e2.y <= 0.0001f && e2.z <= 0.0001f) || (hasFilter && !filter.Intersects(wb2)) || (!hasFilter && wb2.size.magnitude > 25f))
				{
					continue;
				}
				for (int j = 0; j < 8; j++)
				{
					Vector3 w2 = c2 + new Vector3(((j & 1) == 0) ? (0f - e2.x) : e2.x, ((j & 2) == 0) ? (0f - e2.y) : e2.y, ((j & 4) == 0) ? (0f - e2.z) : e2.z);
					Vector3 lp2 = t2.InverseTransformPoint(w2);
					if (!any)
					{
						bLocal = new Bounds(lp2, Vector3.zero);
						any = true;
					}
					else
					{
						bLocal.Encapsulate(lp2);
					}
				}
				used++;
			}
		}
		catch
		{
		}
		if (any)
		{
			if (!_boxLogged)
			{
				_boxLogged = true;
				LogMsg("[ItemTransformUI] selbox renderers=" + total + " used=" + used + " size=" + bLocal.size.magnitude.ToString("0.00"));
			}
			return true;
		}
		if (!_boxLogged)
		{
			_boxLogged = true;
			LogMsg("[ItemTransformUI] selbox renderers=" + total + " used=0 (fallback)");
		}
		try
		{
			Collider col = Prop(_target, "BoundingBoxCollider") as Collider;
			if (col != null)
			{
				Transform t = _target.transform;
				Bounds wb = col.bounds;
				Vector3 c = wb.center;
				Vector3 e = wb.extents;
				for (int i = 0; i < 8; i++)
				{
					Vector3 w = c + new Vector3(((i & 1) == 0) ? (0f - e.x) : e.x, ((i & 2) == 0) ? (0f - e.y) : e.y, ((i & 4) == 0) ? (0f - e.z) : e.z);
					Vector3 lp = t.InverseTransformPoint(w);
					if (!any)
					{
						bLocal = new Bounds(lp, Vector3.zero);
						any = true;
					}
					else
					{
						bLocal.Encapsulate(lp);
					}
				}
				if (any)
				{
					return true;
				}
			}
		}
		catch
		{
		}
		try
		{
			bLocal = new Bounds(Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f));
			return true;
		}
		catch
		{
			return false;
		}
	}

	private void DrawSelectionBox(Camera cam)
	{
		if (!_enabled || !_gizmoMode || _target == null || cam == null)
		{
			HideSelectionBox();
			return;
		}
		if (!TryGetTargetBounds(out var b))
		{
			HideSelectionBox();
			return;
		}
		EnsureBoxUI();
		if (_boxRoot == null)
		{
			return;
		}
		RectTransform canvasRt = ((_root != null) ? _root.GetComponent<RectTransform>() : null);
		if (canvasRt == null)
		{
			HideSelectionBox();
			return;
		}
		Transform tt = _target.transform;
		Vector3 c = b.center;
		Vector3 e = b.extents;
		Vector2[] pts = new Vector2[8];
		for (int j = 0; j < 8; j++)
		{
			Vector3 lp = c + new Vector3(((j & 1) == 0) ? (0f - e.x) : e.x, ((j & 2) == 0) ? (0f - e.y) : e.y, ((j & 4) == 0) ? (0f - e.z) : e.z);
			Vector3 w = tt.TransformPoint(lp);
			Vector3 sp = cam.WorldToScreenPoint(w);
			if (sp.z < 0f)
			{
				HideSelectionBox();
				return;
			}
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, new Vector2(sp.x, sp.y), null, out var lps))
			{
				HideSelectionBox();
				return;
			}
			pts[j] = lps;
		}
		for (int i = 0; i < 12; i++)
		{
			Vector2 a = pts[BoxEdges[i, 0]];
			Vector2 d = pts[BoxEdges[i, 1]] - a;
			RectTransform rectTransform = _boxLine[i].rectTransform;
			rectTransform.anchoredPosition = a;
			rectTransform.sizeDelta = new Vector2(Mathf.Max(1f, d.magnitude), 2f);
			rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * 57.29578f);
			_boxLine[i].gameObject.SetActive(value: true);
		}
		_boxRoot.SetActive(value: true);
	}

	private void CaptureRings()
	{
		_ringMove = FindTransformByName("P_RoomItemDragMoveHandleObject");
		_ringRot = FindTransformByName("P_RoomItemRotationHandleObject");
		if (_ringMove != null)
		{
			_ringMoveRot = _ringMove.rotation;
			_ringMoveWasActive = _ringMove.gameObject.activeSelf;
			_ringMoveScale = _ringMove.localScale;
		}
		if (_ringRot != null)
		{
			_ringRotRot = _ringRot.rotation;
		}
		_ringsCaptured = true;
		LogMsg("[ItemTransformUI] ring force move=" + ((_ringMove != null) ? 1 : 0) + " active=" + ((_ringMove != null && _ringMoveWasActive) ? 1 : 0));
	}

	private static Transform FindTransformByName(string name)
	{
		try
		{
			GameObject go = GameObject.Find(name);
			if (go != null)
			{
				return go.transform;
			}
		}
		catch
		{
		}
		try
		{
			foreach (Transform tr in UnityEngine.Object.FindObjectsOfType<Transform>())
			{
				if (tr != null && tr.name == name)
				{
					return tr;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private void TickFreezeRings()
	{
		if (!_gizmoMode || !_ringsCaptured)
		{
			return;
		}
		try
		{
			if (_ringMove != null)
			{
				if (!_ringMove.gameObject.activeSelf)
				{
					_ringMove.gameObject.SetActive(value: true);
				}
				Vector3 p = ((_target != null) ? _target.transform.position : _ringMove.position);
				try
				{
					if (_target != null && TryGetTargetBounds(out var b))
					{
						Vector3 wc = _target.transform.TransformPoint(b.center);
						p = new Vector3(wc.x, wc.y - b.size.y * 0.5f + 0.01f, wc.z);
					}
				}
				catch
				{
				}
				_ringMove.position = p;
				_ringMove.rotation = _ringMoveRot;
				_ringMove.localScale = _ringMoveScale;
				foreach (Renderer r in _ringMove.GetComponentsInChildren<Renderer>(includeInactive: true))
				{
					if (r != null)
					{
						r.enabled = true;
					}
				}
				foreach (CanvasGroup cg in _ringMove.GetComponentsInChildren<CanvasGroup>(includeInactive: true))
				{
					if (cg != null)
					{
						cg.alpha = 1f;
					}
				}
			}
		}
		catch
		{
			_ringMove = null;
		}
		try
		{
			if (_ringRot != null)
			{
				_ringRot.rotation = _ringRotRot;
			}
		}
		catch
		{
			_ringRot = null;
		}
	}

	private void EnsureRingUI()
	{
		if (!(_root == null) && !(_ringUiRoot != null))
		{
			_ringUiRoot = new GameObject("RoomItemTransformUI_SelRing");
			_ringUiRoot.transform.SetParent(_root.transform, worldPositionStays: false);
			RectTransform rectTransform = _ringUiRoot.AddComponent<RectTransform>();
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.offsetMin = Vector2.zero;
			rectTransform.offsetMax = Vector2.zero;
			for (int i = 0; i < 36; i++)
			{
				GameObject gameObject = new GameObject("d" + i);
				gameObject.transform.SetParent(_ringUiRoot.transform, worldPositionStays: false);
				gameObject.AddComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
				Image img = gameObject.AddComponent<Image>();
				img.raycastTarget = false;
				img.color = new Color(1f, 1f, 1f, 0.85f);
				_ringDash[i] = img;
			}
		}
	}

	private void HideSelectionRing()
	{
		if (_ringUiRoot != null)
		{
			_ringUiRoot.SetActive(value: false);
		}
	}

	private void SpawnRingClone()
	{
		try
		{
			if (_ringClone != null)
			{
				return;
			}
			Transform src = FindTransformByName("P_RoomItemDragMoveHandleObject");
			if (src == null)
			{
				LogMsg("[ItemTransformUI] ring clone: source not found");
				return;
			}
			GameObject root = new GameObject("RoomItemTransformUI_RingClone");
			int parts = 0;
			int skipped = 0;
			string types = "";
			Renderer[] rs = src.GetComponentsInChildren<Renderer>(includeInactive: true);
			int i = 0;
			while (rs != null && i < rs.Length)
			{
				Renderer rd = rs[i];
				if (!(rd == null))
				{
					MeshRenderer mr = rd as MeshRenderer;
					if (mr == null)
					{
						skipped++;
						try
						{
							types = types + rd.GetType().Name + ",";
						}
						catch
						{
						}
					}
					else
					{
						MeshFilter mf = null;
						try
						{
							mf = mr.GetComponent<MeshFilter>();
						}
						catch
						{
						}
						if (mf == null || mf.sharedMesh == null)
						{
							skipped++;
						}
						else
						{
							GameObject go = new GameObject("part" + parts);
							go.transform.SetParent(root.transform, worldPositionStays: false);
							Transform rt = mr.transform;
							try
							{
								go.transform.localPosition = src.InverseTransformPoint(rt.position);
								go.transform.localRotation = Quaternion.Inverse(src.rotation) * rt.rotation;
								go.transform.localScale = rt.lossyScale;
							}
							catch
							{
							}
							go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
							MeshRenderer meshRenderer = go.AddComponent<MeshRenderer>();
							meshRenderer.sharedMaterials = mr.sharedMaterials;
							meshRenderer.enabled = true;
							parts++;
						}
					}
				}
				i++;
			}
			_ringCloneRot = src.rotation;
			root.transform.position = _target.transform.position;
			root.transform.rotation = _ringCloneRot;
			_ringClone = root;
			LogMsg("[ItemTransformUI] ring clone parts=" + parts + " skipped=" + skipped + " types=" + types);
			if (parts == 0)
			{
				DestroyRingClone();
			}
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] ring clone failed: " + e.Message);
			_ringClone = null;
		}
	}

	private void TickRingClone()
	{
		if (_ringClone == null || _target == null)
		{
			return;
		}
		try
		{
			Vector3 p = _target.transform.position;
			if (TryGetTargetBounds(out var b))
			{
				Vector3 wc = _target.transform.TransformPoint(b.center);
				p = new Vector3(wc.x, wc.y - b.size.y * 0.5f + 0.01f, wc.z);
			}
			_ringClone.transform.position = p;
			_ringClone.transform.rotation = _ringCloneRot;
		}
		catch
		{
			DestroyRingClone();
		}
	}

	private void DestroyRingClone()
	{
		try
		{
			if (_ringClone != null)
			{
				UnityEngine.Object.Destroy(_ringClone);
			}
		}
		catch
		{
		}
		_ringClone = null;
	}

	private void DrawSelectionRing(Camera cam)
	{
		if (!_enabled || !_gizmoMode || _target == null || cam == null)
		{
			HideSelectionRing();
			return;
		}
		EnsureRingUI();
		if (_ringUiRoot == null)
		{
			return;
		}
		RectTransform canvasRt = ((_root != null) ? _root.GetComponent<RectTransform>() : null);
		if (canvasRt == null)
		{
			HideSelectionRing();
			return;
		}
		Vector3 wp;
		try
		{
			wp = _target.transform.position;
		}
		catch
		{
			HideSelectionRing();
			return;
		}
		float rx = AxisLength(cam, wp, 0);
		float rz = AxisLength(cam, wp, 2);
		float r = Mathf.Max(0.05f, Mathf.Max(rx, rz));
		float step = (float)Math.PI / 18f;
		for (int i = 0; i < 36; i++)
		{
			float a2 = (float)i * step;
			float a3 = a2 + step * 0.55f;
			Vector3 w0 = wp + new Vector3(Mathf.Cos(a2) * r, 0f, Mathf.Sin(a2) * r);
			Vector3 w1 = wp + new Vector3(Mathf.Cos(a3) * r, 0f, Mathf.Sin(a3) * r);
			Vector3 s0 = cam.WorldToScreenPoint(w0);
			Vector3 s1 = cam.WorldToScreenPoint(w1);
			Vector2 a;
			Vector2 b;
			if (s0.z < 0f || s1.z < 0f)
			{
				_ringDash[i].gameObject.SetActive(value: false);
			}
			else if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, new Vector2(s0.x, s0.y), null, out a))
			{
				_ringDash[i].gameObject.SetActive(value: false);
			}
			else if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, new Vector2(s1.x, s1.y), null, out b))
			{
				_ringDash[i].gameObject.SetActive(value: false);
			}
			else
			{
				DrawLocalSeg(_ringDash[i], a, b, 2f);
			}
		}
		_ringUiRoot.SetActive(value: true);
	}

	private static void DrawLocalSeg(Image img, Vector2 a, Vector2 b, float width)
	{
		try
		{
			Vector2 d = b - a;
			RectTransform rectTransform = img.rectTransform;
			rectTransform.anchoredPosition = a;
			rectTransform.sizeDelta = new Vector2(Mathf.Max(1f, d.magnitude), width);
			rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * 57.29578f);
			img.gameObject.SetActive(value: true);
		}
		catch
		{
		}
	}

	private bool DrawSeg(RectTransform canvasRt, Camera cam, Image img, Vector3 w0, Vector3 w1, float width)
	{
		try
		{
			Vector3 s0 = cam.WorldToScreenPoint(w0);
			Vector3 s1 = cam.WorldToScreenPoint(w1);
			if (s0.z < 0f || s1.z < 0f)
			{
				img.gameObject.SetActive(value: false);
				return false;
			}
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, new Vector2(s0.x, s0.y), null, out var a))
			{
				img.gameObject.SetActive(value: false);
				return false;
			}
			if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, new Vector2(s1.x, s1.y), null, out var b))
			{
				img.gameObject.SetActive(value: false);
				return false;
			}
			Vector2 d = b - a;
			RectTransform rectTransform = img.rectTransform;
			rectTransform.anchoredPosition = a;
			rectTransform.sizeDelta = new Vector2(Mathf.Max(1f, d.magnitude), width);
			rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.y, d.x) * 57.29578f);
			img.gameObject.SetActive(value: true);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static float DistancePointSegment(Vector2 p, Vector2 a, Vector2 b)
	{
		Vector2 ab = b - a;
		float l2 = ab.sqrMagnitude;
		if (l2 < 0.0001f)
		{
			return Vector2.Distance(p, a);
		}
		float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
		Vector2 proj = a + ab * t;
		return Vector2.Distance(p, proj);
	}

	private void BeginGizmoDrag(Camera cam, int axis)
	{
		Vector3 wp;
		try
		{
			wp = _target.transform.position;
		}
		catch
		{
			return;
		}
		_gizmoDragAxis = axis;
		_gizmoDragTargetPtr = Ptr(_target);
		_gizmoStartPos = _target.transform.localPosition;
		_gizmoRot = _target.transform.localEulerAngles.y;
		_gizmoStartMouse = PointerPos();
		_gizmoEdgePx = 0f;
		_gizmoEdgeSign = 0f;
		_gizmoLastPx = 0f;
		_gizmoWorldLen = AxisLength(cam, wp, axis);
		Vector3 sp0 = cam.WorldToScreenPoint(wp);
		Vector3 sp1 = cam.WorldToScreenPoint(wp + AxisWorld(axis) * _gizmoWorldLen);
		Vector2 sd = new Vector2(sp1.x - sp0.x, sp1.y - sp0.y);
		_gizmoScreenLen = Mathf.Max(1f, sd.magnitude);
		_gizmoScreenDir = ((sd.sqrMagnitude > 0.0001f) ? sd.normalized : new Vector2(1f, 0f));
		_gizmoDragging = true;
		Diag("gizmo drag start axis=" + axis + " pxLen=" + (int)_gizmoScreenLen);
	}

	private void UpdateGizmoDrag(Camera cam)
	{
		if (_target == null || Ptr(_target) != _gizmoDragTargetPtr)
		{
			_gizmoDragging = false;
			return;
		}
		Vector2 i = PointerPos();
		float px = Vector2.Dot(i - _gizmoStartMouse, _gizmoScreenDir);
		float dp = px - _gizmoLastPx;
		if (Mathf.Abs(dp) > 0.05f)
		{
			_gizmoEdgeSign = Mathf.Sign(dp);
		}
		_gizmoLastPx = px;
		if ((i.x <= 2f || i.x >= (float)Screen.width - 2f || i.y <= 2f || i.y >= (float)Screen.height - 2f) && Mathf.Abs(_gizmoEdgeSign) > 0.1f)
		{
			_gizmoEdgePx += _gizmoEdgeSign * 800f * Mathf.Max(0.0001f, Time.unscaledDeltaTime);
		}
		px += _gizmoEdgePx;
		float scale = ((_prefDragScale != null && _prefDragScale.Value > 0f) ? _prefDragScale.Value : 0.3f);
		float d = px / _gizmoScreenLen * _gizmoWorldLen * scale;
		Vector3 pos = _gizmoStartPos;
		if (_gizmoDragAxis == 0)
		{
			pos.x += d;
		}
		else if (_gizmoDragAxis == 1)
		{
			pos.y += d;
		}
		else
		{
			pos.z += d;
		}
		_gizmoLastPos = pos;
		WriteBack(pos, _gizmoRot, refresh: false);
	}

	private void Diag(string msg)
	{
		if (_prefVerboseDiag != null && _prefVerboseDiag.Value && _diag > 0)
		{
			_diag--;
			LogMsg("[ItemTransformUI] " + msg);
		}
	}

	private InputField FocusedField()
	{
		for (int j = 0; j < _inputs.Length; j++)
		{
			if (_inputs[j] != null && _inputs[j].isFocused)
			{
				return _inputs[j];
			}
		}
		for (int i = 0; i < _zoneInputs.Length; i++)
		{
			if (_zoneInputs[i] != null && _zoneInputs[i].isFocused)
			{
				return _zoneInputs[i];
			}
		}
		if (_scaleInput != null && _scaleInput.isFocused)
		{
			return _scaleInput;
		}
		if (_rotateSpeedInput != null && _rotateSpeedInput.isFocused)
		{
			return _rotateSpeedInput;
		}
		if (_stepInput != null && _stepInput.isFocused)
		{
			return _stepInput;
		}
		if (_zoneStepInput != null && _zoneStepInput.isFocused)
		{
			return _zoneStepInput;
		}
		try
		{
			EventSystem es = EventSystem.current;
			if (es != null && es.currentSelectedGameObject != null)
			{
				InputField f = es.currentSelectedGameObject.GetComponent<InputField>();
				if (f != null)
				{
					return f;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private void ClearFieldFocus()
	{
		try
		{
			InputField f = _focusField;
			if (f != null)
			{
				try { f.DeactivateInputField(); } catch { }
			}
			if (EventSystem.current != null)
			{
				EventSystem.current.SetSelectedGameObject(null);
			}
		}
		catch { }
		_focusField = null;
		_fieldEdited = false;
	}

	// d1: 提交当前正在编辑且已改动的输入框（失焦/关闭面板/切页签/选别的物品/点面板内其它按钮时调用）
	private void CommitFocusedEdit()
	{
		try
		{
			InputField f = _focusField;
			if (f == null)
			{
				f = FocusedField();
			}
			if (f != null && _fieldEdited)
			{
				_fieldEdited = false;
				f.onEndEdit.Invoke(f.text);
			}
		}
		catch
		{
		}
	}

	// d1: UserRoomItemPlacementData.PlacedPosition 原生布局（gogh 4.1.2）：
	// Nullable<Vector3> 字段 hasValue@0x28, x@0x2C, y@0x30, z@0x34（与联机 mod 的 SetNullableVector3 同布局）
	private bool TryReadPlacementPosRaw(out Vector3 v)
	{
		v = Vector3.zero;
		try
		{
			if (_targetData == null)
			{
				return false;
			}
			Il2CppObjectBase ob = _targetData as Il2CppObjectBase;
			if (ob == null)
			{
				return false;
			}
			IntPtr p = ob.Pointer;
			if (p == IntPtr.Zero || Marshal.ReadByte(p, 0x28) == 0)
			{
				return false;
			}
			float x = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(p, 0x2C));
			float y = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(p, 0x30));
			float z = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(p, 0x34));
			if (float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(y) || float.IsInfinity(z))
			{
				return false;
			}
			v = new Vector3(x, y, z);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private void WritePlacementPosRaw(Vector3 v)
	{
		try
		{
			if (_targetData == null)
			{
				return;
			}
			Il2CppObjectBase ob = _targetData as Il2CppObjectBase;
			if (ob == null)
			{
				return;
			}
			IntPtr p = ob.Pointer;
			if (p == IntPtr.Zero)
			{
				return;
			}
			Marshal.WriteInt32(p, 0x2C, BitConverter.SingleToInt32Bits(v.x));
			Marshal.WriteInt32(p, 0x30, BitConverter.SingleToInt32Bits(v.y));
			Marshal.WriteInt32(p, 0x34, BitConverter.SingleToInt32Bits(v.z));
			Marshal.WriteByte(p, 0x28, 1);
		}
		catch
		{
		}
	}

	private static char KeyChar(Keyboard kb)
	{
		if (kb.digit0Key.wasPressedThisFrame)
		{
			return '0';
		}
		if (kb.digit1Key.wasPressedThisFrame)
		{
			return '1';
		}
		if (kb.digit2Key.wasPressedThisFrame)
		{
			return '2';
		}
		if (kb.digit3Key.wasPressedThisFrame)
		{
			return '3';
		}
		if (kb.digit4Key.wasPressedThisFrame)
		{
			return '4';
		}
		if (kb.digit5Key.wasPressedThisFrame)
		{
			return '5';
		}
		if (kb.digit6Key.wasPressedThisFrame)
		{
			return '6';
		}
		if (kb.digit7Key.wasPressedThisFrame)
		{
			return '7';
		}
		if (kb.digit8Key.wasPressedThisFrame)
		{
			return '8';
		}
		if (kb.digit9Key.wasPressedThisFrame)
		{
			return '9';
		}
		if (kb.numpad0Key.wasPressedThisFrame)
		{
			return '0';
		}
		if (kb.numpad1Key.wasPressedThisFrame)
		{
			return '1';
		}
		if (kb.numpad2Key.wasPressedThisFrame)
		{
			return '2';
		}
		if (kb.numpad3Key.wasPressedThisFrame)
		{
			return '3';
		}
		if (kb.numpad4Key.wasPressedThisFrame)
		{
			return '4';
		}
		if (kb.numpad5Key.wasPressedThisFrame)
		{
			return '5';
		}
		if (kb.numpad6Key.wasPressedThisFrame)
		{
			return '6';
		}
		if (kb.numpad7Key.wasPressedThisFrame)
		{
			return '7';
		}
		if (kb.numpad8Key.wasPressedThisFrame)
		{
			return '8';
		}
		if (kb.numpad9Key.wasPressedThisFrame)
		{
			return '9';
		}
		if (kb.periodKey.wasPressedThisFrame || kb.numpadPeriodKey.wasPressedThisFrame)
		{
			return '.';
		}
		if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame)
		{
			return '-';
		}
		return '\0';
	}

	private void HandleFieldInput()
	{
		InputField f = FocusedField();
		if (f != _focusField)
		{
			InputField prev = _focusField;
			bool prevEdited = _fieldEdited;
			_focusField = f;
			_fieldEdited = false;
			if (prev != null && prevEdited)
			{
				// d1: 输入框失焦（点了别的输入框/按钮/面板外）原来不提交，只把 _fieldEdited 清零 ——
				// 面板留着刚输入的数字但物体/URD 都没变（"改的位置失效"）。失焦时按 Enter 同样路径提交。
				try
				{
					prev.onEndEdit.Invoke(prev.text);
				}
				catch
				{
				}
				_focusField = f;
				_fieldEdited = false;
			}
			if (f != null)
			{
				Diag("field focus on (kb=" + (Keyboard.current != null) + ")");
			}
		}
		if (_focusField == null)
		{
			return;
		}
		Keyboard kb = Keyboard.current;
		if (kb == null)
		{
			return;
		}
		f = _focusField;
		if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
		{
			try
			{
				f.onEndEdit.Invoke(f.text);
			}
			catch
			{
			}
			ClearFieldFocus();
			return;
		}
		bool ctrl = false;
		try
		{
			ctrl = kb.ctrlKey.isPressed;
		}
		catch
		{
		}
		if (ctrl)
		{
			if (kb.vKey.wasPressedThisFrame)
			{
				PasteClipboard(f);
				return;
			}
			if (kb.cKey.wasPressedThisFrame)
			{
				CopySelection(f, cut: false);
				return;
			}
			if (kb.xKey.wasPressedThisFrame)
			{
				CopySelection(f, cut: true);
				_fieldEdited = true;
				return;
			}
			if (kb.aKey.wasPressedThisFrame)
			{
				string all = f.text ?? "";
				f.selectionAnchorPosition = 0;
				f.selectionFocusPosition = all.Length;
				return;
			}
		}
		if (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame)
		{
			string t = f.text ?? "";
			int a = f.selectionAnchorPosition;
			int b = f.selectionFocusPosition;
			int s = ((a < b) ? a : b);
			int e = ((a < b) ? b : a);
			if (s < 0)
			{
				s = 0;
			}
			if (s > t.Length)
			{
				s = t.Length;
			}
			if (e > t.Length)
			{
				e = t.Length;
			}
			if (e < s)
			{
				e = s;
			}
			string nt;
			int caret;
			if (e > s)
			{
				nt = t.Remove(s, e - s);
				caret = s;
			}
			else if (s > 0)
			{
				nt = t.Remove(s - 1, 1);
				caret = s - 1;
			}
			else
			{
				nt = t;
				caret = 0;
			}
			f.text = nt;
			f.caretPosition = Mathf.Clamp(caret, 0, nt.Length);
			_fieldEdited = true;
			return;
		}
		char c = KeyChar(kb);
		if (c == '\0')
		{
			return;
		}
		string cur = f.text ?? "";
		string next;
		int pos;
		if (!_fieldEdited)
		{
			next = c.ToString();
			pos = 1;
			_fieldEdited = true;
		}
		else
		{
			int a2 = f.selectionAnchorPosition;
			int b2 = f.selectionFocusPosition;
			int s2 = ((a2 < b2) ? a2 : b2);
			int e2 = ((a2 < b2) ? b2 : a2);
			if (s2 < 0)
			{
				s2 = 0;
			}
			if (s2 > cur.Length)
			{
				s2 = cur.Length;
			}
			if (e2 > cur.Length)
			{
				e2 = cur.Length;
			}
			if (e2 < s2)
			{
				e2 = s2;
			}
			next = cur.Substring(0, s2) + c + cur.Substring(e2);
			pos = s2 + 1;
		}
		if (f.characterLimit <= 0 || next.Length <= f.characterLimit)
		{
			f.text = next;
			f.caretPosition = pos;
		}
	}

	private static void SelectionRange(InputField f, string text, out int start, out int end)
	{
		int a = f.selectionAnchorPosition;
		int b = f.selectionFocusPosition;
		start = ((a < b) ? a : b);
		end = ((a < b) ? b : a);
		if (start < 0)
		{
			start = 0;
		}
		if (end < 0)
		{
			end = 0;
		}
		if (start > text.Length)
		{
			start = text.Length;
		}
		if (end > text.Length)
		{
			end = text.Length;
		}
		if (end < start)
		{
			end = start;
		}
	}

	private static string FilterNumeric(string s)
	{
		StringBuilder sb = new StringBuilder(s.Length);
		foreach (char c in s)
		{
			if ((c >= '0' && c <= '9') || c == '.' || c == '-')
			{
				sb.Append(c);
			}
		}
		return sb.ToString();
	}

	private void PasteClipboard(InputField f)
	{
		string clip = null;
		try
		{
			clip = GUIUtility.systemCopyBuffer;
		}
		catch
		{
		}
		if (string.IsNullOrEmpty(clip))
		{
			return;
		}
		string filtered = FilterNumeric(clip);
		if (filtered.Length == 0)
		{
			return;
		}
		string cur = f.text ?? "";
		string next;
		int caret;
		if (!_fieldEdited)
		{
			next = filtered;
			caret = filtered.Length;
			_fieldEdited = true;
		}
		else
		{
			SelectionRange(f, cur, out var s, out var e);
			next = cur.Substring(0, s) + filtered + cur.Substring(e);
			caret = s + filtered.Length;
		}
		if (f.characterLimit > 0 && next.Length > f.characterLimit)
		{
			next = next.Substring(0, f.characterLimit);
			if (caret > next.Length)
			{
				caret = next.Length;
			}
		}
		f.text = next;
		f.caretPosition = Mathf.Clamp(caret, 0, next.Length);
	}

	private static void CopySelection(InputField f, bool cut)
	{
		string text = f.text ?? "";
		SelectionRange(f, text, out var s, out var e);
		string sel = ((e > s) ? text.Substring(s, e - s) : text);
		if (!string.IsNullOrEmpty(sel))
		{
			try
			{
				GUIUtility.systemCopyBuffer = sel;
			}
			catch
			{
			}
			if (cut && e > s)
			{
				f.caretPosition = Mathf.Clamp(max: (f.text = text.Remove(s, e - s)).Length, value: s, min: 0);
			}
		}
	}

	private static List<Camera> CandidateCameras()
	{
		float now = Time.realtimeSinceStartup;
		if (_cameraCache != null && now - _cameraCacheAt < 1f)
		{
			return _cameraCache;
		}
		List<Camera> list = new List<Camera>();
		try
		{
			Camera main = Camera.main;
			if (main != null)
			{
				list.Add(main);
			}
		}
		catch
		{
		}
		try
		{
			Camera[] all = Camera.allCameras;
			if (all != null)
			{
				List<Camera> rest = new List<Camera>();
				Camera[] array = all;
				foreach (Camera c in array)
				{
					if (c == null || list.Contains(c))
					{
						continue;
					}
					try
					{
						if (c.targetTexture != null)
						{
							continue;
						}
					}
					catch
					{
					}
					rest.Add(c);
				}
				rest.Sort((Camera a, Camera b) => b.depth.CompareTo(a.depth));
				list.AddRange(rest);
			}
		}
		catch
		{
		}
		_cameraCache = list;
		_cameraCacheAt = now;
		return list;
	}

	private void HandleClick()
	{
		if (!ClickPressed() || GizmoBlocksSelection() || PointerOverOwnPanel())
		{
			return;
		}
		if (IsPointerOverUi())
		{
			Diag("click over game UI (continuing)");
		}
		List<Camera> cams = CandidateCameras();
		if (cams.Count == 0)
		{
			Diag("click: no camera at all");
			return;
		}
		Vector3 sp = PointerPos();
		for (int ci = 0; ci < cams.Count; ci++)
		{
			Ray ray;
			try
			{
				ray = cams[ci].ScreenPointToRay(sp);
			}
			catch
			{
				continue;
			}
			RaycastHit[] hits;
			try
			{
				hits = Physics.RaycastAll(ray, 1000f, -1, QueryTriggerInteraction.Collide);
			}
			catch
			{
				continue;
			}
			if (hits == null || hits.Length == 0)
			{
				continue;
			}
			List<RaycastHit> list = new List<RaycastHit>();
			RaycastHit[] array = hits;
			foreach (RaycastHit h in array)
			{
				list.Add(h);
			}
			list.Sort((RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
			for (int i = 0; i < list.Count; i++)
			{
				Collider col = list[i].collider;
				if (col == null)
				{
					continue;
				}
				string path = PathOf(col.transform);
				if (path.IndexOf("/RoomItemsParent/", StringComparison.Ordinal) < 0)
				{
					Diag("path not RoomItemsParent (continuing): " + path);
				}
				Component c = FindHandlerUp(col.transform);
				if (c == null)
				{
					Diag("skip (no RoomItemObjectHandler): " + path);
					continue;
				}
				object data = null;
				try
				{
					PropertyInfo p = c.GetType().GetProperty("UserRoomItemPlacementData");
					if (p != null)
					{
						data = p.GetValue(c);
					}
				}
				catch
				{
					data = null;
				}
				if (data == null)
				{
					Diag("no placement data (continuing): " + path);
				}
				Diag("hit item: " + col.gameObject.name + " (cam " + ci + " '" + cams[ci].name + "')");
				Select(c);
				return;
			}
			if (ci == 0)
			{
				Diag("click: " + list.Count + " hit(s) on first cam '" + cams[ci].name + "' but none is a room item -> " + list[0].collider.gameObject.name);
			}
		}
		Diag("click: no room item found from " + cams.Count + " camera(s)");
	}

	private static Component Retype(Component c, Type type)
	{
		if (c == null || type == null)
		{
			return c;
		}
		try
		{
			if (c.GetType() == type)
			{
				return c;
			}
			if ((object)c != null)
			{
				Component wc = Activator.CreateInstance(type, c.Pointer) as Component;
				if (wc != null)
				{
					return wc;
				}
			}
		}
		catch
		{
		}
		return c;
	}

	private Component FindHandlerUp(Transform t)
	{
		while (t != null)
		{
			try
			{
				Component c = t.GetComponent(Il2CppType.From(_handlerType));
				if (c != null)
				{
					return Retype(c, _handlerType);
				}
			}
			catch
			{
			}
			t = t.parent;
		}
		return null;
	}

	private bool TryHook()
	{
		try
		{
			Type t = FindType("CurrentSelectRoomObjectSetter");
			if (t == null)
			{
				if (_hookLog++ < 3)
				{
					LogMsg("[ItemTransformUI] hook: CurrentSelectRoomObjectSetter not found yet");
				}
				return false;
			}
			MethodInfo target = null;
			MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo i in methods)
			{
				ParameterInfo[] ps = i.GetParameters();
				if (ps.Length == 1 && ps[0].ParameterType.Name == "RoomItemPlacementId")
				{
					target = i;
					break;
				}
			}
			if (target == null)
			{
				MelonLogger.Warning("[ItemTransformUI] hook: SetSelectRoomObject(RoomItemPlacementId) not found");
				return true;
			}
			if (_harmony == null)
			{
				_harmony = new HarmonyLib.Harmony("com.xingmang.roomitemtransformui");
			}
			MethodInfo post = typeof(ItemTransformUIMod).GetMethod("OnSelectSet", BindingFlags.Static | BindingFlags.NonPublic);
			MethodInfo pre = typeof(ItemTransformUIMod).GetMethod("OnSelectPrefix", BindingFlags.Static | BindingFlags.NonPublic);
			_harmony.Patch(target, new HarmonyMethod(pre), new HarmonyMethod(post));
			LogMsg("[ItemTransformUI] hooked selection setter: " + target.Name);
			return true;
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] selection hook failed: " + e.Message);
			return true;
		}
	}

	private bool TryHookPutType()
	{
		try
		{
			if (_handlerType == null)
			{
				return false;
			}
			PropertyInfo p = _handlerType.GetProperty("ItemPutType", BindingFlags.Instance | BindingFlags.Public);
			if (p == null)
			{
				MelonLogger.Warning("[ItemTransformUI] puttype: ItemPutType property not found");
				return true;
			}
			MethodInfo getter = p.GetMethod;
			if (getter == null)
			{
				MelonLogger.Warning("[ItemTransformUI] puttype: getter not found");
				return true;
			}
			if (_harmony == null)
			{
				_harmony = new HarmonyLib.Harmony("com.xingmang.roomitemtransformui");
			}
			MethodInfo pre = typeof(ItemTransformUIMod).GetMethod("ItemPutTypePrefix", BindingFlags.Static | BindingFlags.NonPublic);
			_harmony.Patch(getter, new HarmonyMethod(pre));
			LogMsg("[ItemTransformUI] hooked ItemPutType getter");
			return true;
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] puttype hook failed: " + e.Message);
			return true;
		}
	}

	private static bool ItemPutTypePrefix(object __instance, ref RoomItemPutType __result)
	{
		if (_putTypeOverrides.Count == 0)
		{
			return true;
		}
		try
		{
			if (__instance == null)
			{
				return true;
			}
			string id = PlacementIdOf(__instance);
			if (id == null)
			{
				return true;
			}
			if (_putTypeOverrides.TryGetValue(id, out var t))
			{
				__result = t;
				return false;
			}
		}
		catch
		{
		}
		return true;
	}

	private void TryHookCameraInput()
	{
		if (_cameraHooked || DateTime.UtcNow < _nextCameraHookTry)
		{
			return;
		}
		_nextCameraHookTry = DateTime.UtcNow.AddSeconds(5.0);
		try
		{
			try
			{
				Assembly.Load("Il2CppDomainAssemblyDefinition");
			}
			catch
			{
			}
			try
			{
				Assembly.Load("Il2CppViewAssemblyDefinition");
			}
			catch
			{
			}
			try
			{
				Assembly.Load("Il2CppInstallerAssemblyDefinition");
			}
			catch
			{
			}
			try
			{
				Assembly.Load("Il2CppPresenterAssemblyDefinition");
			}
			catch
			{
			}
			Type t = FindType("RoomCameraInputManager");
			if (!(t == null))
			{
				if (_harmony == null)
				{
					_harmony = new HarmonyLib.Harmony("com.xingmang.roomitemtransformui");
				}
				bool move = PatchCamera(t, "GetCameraMoveInputByScroll", "CameraMoveBlockPrefix");
				bool zoom = PatchCamera(t, "GetZoomInputByScroll", "ZoomBlockPrefix");
				if (move || zoom)
				{
					_cameraHooked = true;
					LogMsg("[ItemTransformUI] hooked room camera wheel (panel blocks scroll only) scrollMove=" + move + " scrollZoom=" + zoom);
				}
			}
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] camera input hook failed: " + e.Message);
		}
	}

	private bool PatchCamera(Type t, string method, string prefixName)
	{
		try
		{
			MethodInfo target = null;
			MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo i in methods)
			{
				if (i.Name == method && i.GetParameters().Length == 0)
				{
					target = i;
					break;
				}
			}
			if (target == null)
			{
				return false;
			}
			MethodInfo pre = typeof(ItemTransformUIMod).GetMethod(prefixName, BindingFlags.Static | BindingFlags.NonPublic);
			if (pre == null)
			{
				return false;
			}
			_harmony.Patch(target, new HarmonyMethod(pre));
			return true;
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] patch " + method + " failed: " + e.Message);
			return false;
		}
	}

	private static bool PanelBlocksCamera()
	{
		ItemTransformUIMod self = _self;
		if (self == null || !self._enabled)
		{
			return false;
		}
		try
		{
			return self.PointerOverOwnPanel();
		}
		catch
		{
			return false;
		}
	}

	private static void DiagStatic(string msg)
	{
		try
		{
			_self?.Diag(msg);
		}
		catch
		{
		}
	}

	private static bool CameraMoveBlockPrefix(ref Vector3 __result)
	{
		try
		{
			if (PanelBlocksCamera())
			{
				__result = Vector3.zero;
				DiagStatic("block camera move (key/scroll)");
				return false;
			}
		}
		catch
		{
		}
		return true;
	}

	private static bool CameraRotBlockPrefix(ref Vector2 __result)
	{
		try
		{
			if (PanelBlocksCamera())
			{
				__result = Vector2.zero;
				return false;
			}
		}
		catch
		{
		}
		return true;
	}

	private static bool ZoomBlockPrefix(ref float __result)
	{
		try
		{
			if (PanelBlocksCamera())
			{
				__result = 0f;
				return false;
			}
		}
		catch
		{
		}
		return true;
	}

	private bool TryHookGizmoDrag()
	{
		try
		{
			if (DateTime.UtcNow < _nextDragHookTry)
			{
				return false;
			}
			_nextDragHookTry = DateTime.UtcNow.AddSeconds(2.0);
			if (_harmony == null)
			{
				_harmony = new HarmonyLib.Harmony("com.xingmang.roomitemtransformui");
			}
			MethodInfo pre = typeof(ItemTransformUIMod).GetMethod("GizmoDragBlockPrefix", BindingFlags.Static | BindingFlags.NonPublic);
			int i = 0;
			int cand = 0;
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly asm in assemblies)
			{
				Type[] types;
				try
				{
					types = asm.GetTypes();
				}
				catch
				{
					continue;
				}
				Type[] array = types;
				foreach (Type t in array)
				{
					if (!(t == null) && !(t.Name != "RoomRaycastManagerObjectPresenter"))
					{
						cand++;
						i += PatchDragGates(t, pre);
					}
				}
			}
			LogMsg("[ItemTransformUI] gizmo drag-block patched=" + i + "/2 types=" + cand);
			if (i == 0)
			{
				return false;
			}
			_dragHooked = true;
			return true;
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] gizmo drag hook: " + e.Message);
			_dragHooked = true;
			return true;
		}
	}

	private int PatchDragGates(Type t, MethodInfo pre)
	{
		int j = 0;
		string[] array = new string[2] { "b__54_2", "b__54_3" };
		foreach (string key in array)
		{
			MethodInfo i = null;
			MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo mi2 in methods)
			{
				if (mi2.Name != null && mi2.Name.Contains(key))
				{
					i = mi2;
					break;
				}
			}
			if (i == null)
			{
				Type[] nestedTypes = t.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);
				for (int l = 0; l < nestedTypes.Length; l++)
				{
					methods = nestedTypes[l].GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					foreach (MethodInfo mi in methods)
					{
						if (mi.Name != null && mi.Name.Contains(key))
						{
							i = mi;
							break;
						}
					}
					if (i != null)
					{
						break;
					}
				}
			}
			if (!(i == null))
			{
				_harmony.Patch(i, new HarmonyMethod(pre));
				LogMsg("[ItemTransformUI] gizmo drag gate: " + i.DeclaringType.Name + "." + i.Name);
				j++;
			}
		}
		return j;
	}

	private bool TryHookSelectionBlock()
	{
		try
		{
			if (DateTime.UtcNow < _nextSelHookTry)
			{
				return false;
			}
			_nextSelHookTry = DateTime.UtcNow.AddSeconds(5.0);
			if (_selPatched.Count > 0 && _selScans >= 3)
			{
				return true;
			}
			_selScans++;
			if (_harmony == null)
			{
				_harmony = new HarmonyLib.Harmony("com.xingmang.roomitemtransformui");
			}
			MethodInfo pre = typeof(ItemTransformUIMod).GetMethod("LockedSelectPrefix", BindingFlags.Static | BindingFlags.NonPublic);
			int j = 0;
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly asm in assemblies)
			{
				Type[] types;
				try
				{
					types = asm.GetTypes();
				}
				catch
				{
					continue;
				}
				Type[] array = types;
				foreach (Type t in array)
				{
					if (t == null)
					{
						continue;
					}
					MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					foreach (MethodInfo i in methods)
					{
						if (i.Name == null || !i.Name.Contains("RequestSelectPlacedRoomItem"))
						{
							continue;
						}
						string key = (t.FullName ?? t.Name) + "::" + i.Name;
						if (!_selPatched.Contains(key))
						{
							try
							{
								_harmony.Patch(i, new HarmonyMethod(pre));
								_selPatched.Add(key);
								j++;
								LogMsg("[ItemTransformUI] lock-select gate: " + t.Name + "." + i.Name);
							}
							catch
							{
							}
						}
					}
				}
			}
			if (j > 0)
			{
				LogMsg("[ItemTransformUI] lock-select patched +" + j + " total=" + _selPatched.Count);
			}
			return _selPatched.Count > 0;
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] lock-select hook: " + e.Message);
			return true;
		}
	}

	private bool GizmoBlocksSelection()
	{
		if (_gizmoMode)
		{
			if (_gizmoAxis < 0 && _gizmoActiveAxis < 0)
			{
				return _gizmoDragging;
			}
			return true;
		}
		return false;
	}

	private static bool LockedSelectPrefix(MethodBase __originalMethod)
	{
		try
		{
			ItemTransformUIMod self = _self;
			if (self != null && self.GizmoBlocksSelection())
			{
				if (DateTime.UtcNow >= _lastLockLog)
				{
					_lastLockLog = DateTime.UtcNow.AddSeconds(1.0);
					string where = ((__originalMethod != null) ? (((__originalMethod.DeclaringType != null) ? __originalMethod.DeclaringType.Name : "?") + "." + __originalMethod.Name) : "?");
					LogMsg("[ItemTransformUI] req_select blocked at " + where);
				}
				return false;
			}
		}
		catch
		{
		}
		return true;
	}

	private static bool GizmoDragBlockPrefix(ref bool __result)
	{
		try
		{
			ItemTransformUIMod self = _self;
			if (self != null && self._gizmoMode)
			{
				__result = false;
				self._dragBlocked++;
				if (self._dragBlocked <= 3)
				{
					LogMsg("[ItemTransformUI] gizmo drag blocked n=" + self._dragBlocked);
				}
				return false;
			}
		}
		catch
		{
		}
		return true;
	}

	private void TogglePanelVisible()
	{
		try
		{
			if (!(_panel == null))
			{
				bool show = !_panel.activeSelf;
				if (!show)
				{
					CommitFocusedEdit();
					ClearFieldFocus();
				}
				_panel.SetActive(show);
				LogMsg("[ItemTransformUI] panel " + (show ? "shown" : "hidden"));
			}
		}
		catch
		{
		}
	}

	private static bool OnSelectPrefix()
	{
		try
		{
			ItemTransformUIMod self = _self;
			if (self == null)
			{
				return true;
			}
			if (!self._enabled)
			{
				return true;
			}
			if (self.SelectionSuppressed())
			{
				self.Diag("prefix: selection suppressed after close");
				return false;
			}
			if (self.GizmoBlocksSelection())
			{
				if (DateTime.UtcNow >= _lastLockLog)
				{
					_lastLockLog = DateTime.UtcNow.AddSeconds(1.0);
					LogMsg("[ItemTransformUI] sel_pre blocked (axis locked)");
				}
				return false;
			}
			if (self.PointerOverOwnPanel())
			{
				self.Diag("prefix: pointer over own panel, game selection blocked");
				return false;
			}
		}
		catch
		{
		}
		return true;
	}

	private static void OnSelectSet(object __instance, object __0)
	{
		try
		{
			ItemTransformUIMod self = _self;
			if (self == null || __0 == null || !self._enabled)
			{
				return;
			}
			if (self.SelectionSuppressed())
			{
				self.Diag("hook: selection suppressed after close");
				return;
			}
			if (self.PointerOverOwnPanel())
			{
				self.Diag("hook: pointer over own panel, selection ignored");
				return;
			}
			object vars = Prop(__instance, "RoomSceneVariablesReadOnly");
			object dict = Prop(vars, "PlacedRoomObjectList");
			Component c = DictGet(dict, __0) as Component;
			if (c == null)
			{
				self.Diag("hook: placement id not found (vars=" + ((vars == null) ? "null" : "ok") + " dict=" + ((dict == null) ? "null" : "ok") + ")");
				return;
			}
			if (self.GizmoBlocksSelection())
			{
				if (DateTime.UtcNow >= _lastLockLog)
				{
					_lastLockLog = DateTime.UtcNow.AddSeconds(1.0);
					LogMsg("[ItemTransformUI] sel_set while locked (target kept)");
				}
				if (self._target != null && Ptr(c) != Ptr(self._target))
				{
					return;
				}
			}
			string path = PathOf(c.transform);
			if (path.IndexOf("/RoomItemsParent/", StringComparison.Ordinal) < 0)
			{
				self.Diag("hook: path not RoomItemsParent (continuing): " + path);
			}
			if (Prop(c, "UserRoomItemPlacementData") == null)
			{
				self.Diag("hook: no placement data (continuing): " + path);
			}
			self.Diag("hook select: " + path);
			self.Select(c);
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] select hook error: " + e.Message);
		}
	}

	private static object DictGet(object dict, object key)
	{
		if (dict == null || key == null)
		{
			return null;
		}
		try
		{
			Type t = dict.GetType();
			PropertyInfo item = t.GetProperty("Item");
			if (item != null)
			{
				return item.GetValue(dict, new object[1] { key });
			}
			MethodInfo mi = t.GetMethod("get_Item");
			if (mi != null)
			{
				return mi.Invoke(dict, new object[1] { key });
			}
			MethodInfo tv = t.GetMethod("TryGetValue");
			if (tv != null)
			{
				object[] args = new object[2] { key, null };
				object r = tv.Invoke(dict, args);
				bool ok = default(bool);
				int num;
				if (r is bool)
				{
					ok = (bool)r;
					num = 1;
				}
				else
				{
					num = 0;
				}
				if (((uint)num & (ok ? 1u : 0u)) != 0)
				{
					return args[1];
				}
			}
			if (dict is IEnumerable en)
			{
				string want = key.ToString();
				foreach (object kv in en)
				{
					object i = Prop(kv, "Key");
					if (i != null && i.ToString() == want)
					{
						return Prop(kv, "Value");
					}
				}
			}
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] dict lookup failed: " + e.Message);
		}
		return null;
	}

	private void Select(Component handler)
	{
		Diag("selected: " + handler.gameObject.name);
		if (!_allowSelectOverPanel && PointerOverOwnPanel())
		{
			Diag("select skipped (pointer over own panel)");
			return;
		}
		CommitFocusedEdit();
		ClearFieldFocus();
		bool same = _target != null && Ptr(_target) != IntPtr.Zero && Ptr(handler) == Ptr(_target);
		_target = handler;
		_targetData = null;
		try
		{
			PropertyInfo p = handler.GetType().GetProperty("UserRoomItemPlacementData");
			if (p != null)
			{
				_targetData = p.GetValue(handler);
			}
		}
		catch
		{
			_targetData = null;
		}
		try
		{
			bool hasData = false;
			if (_targetData != null)
			{
				Type dt = _targetData.GetType();
				hasData = dt.GetProperty("Scale") != null || dt.GetField("Scale") != null;
			}
			bool hasHandler = handler.GetType().GetMethod("GetPlacementScale", Type.EmptyTypes) != null && FindScaleSetter(handler.GetType()) != null;
			_scaleAvailable = hasData || hasHandler;
		}
		catch
		{
			_scaleAvailable = false;
		}
		if (!_scaleAvailable && !_scaleWarned)
		{
			_scaleWarned = true;
			MelonLogger.Warning("[ItemTransformUI] placement data has no Scale field; scale row disabled (game < 4.1.1?)");
		}
		if (!ReadData(out var pos, out var rot))
		{
			pos = _target.transform.localPosition;
			rot = _target.transform.localEulerAngles.y;
		}
		if (!ReadScale(out var sc))
		{
			sc = _scaleDefault;
		}
		if (!same)
		{
			_initialPos = pos;
			_initialRot = rot;
			_initialScale = sc;
		}
		LogDiagnostics(handler, pos, rot);
		EnsureUI();
		_panel.SetActive(value: true);
		RefreshPutTypeRow();
		RefreshItemDropdown();
		if (same)
		{
			if (_mode == 1)
			{
				RefreshZone();
			}
			else
			{
				RefreshFromTarget();
			}
			UpdateTitle();
		}
		else
		{
			_zones.Clear();
			_zoneOwners.Clear();
			_zoneTarget = null;
			SetMode(_mode);
		}
	}

	private static string Trunc(string s, int n)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		if (s.Length > n)
		{
			return s.Substring(0, n) + "…";
		}
		return s;
	}

	private string ItemName(Component handler)
	{
		string s = TrimName(Prop(handler, "RoomItemName"));
		if (s != null)
		{
			return s;
		}
		s = TrimName(Prop(Prop(handler, "UserCustomRoomItemData"), "Name"));
		if (s != null)
		{
			return s;
		}
		s = TrimName(LocalizedNameOf(handler));
		if (s != null)
		{
			return s;
		}
		return "";
	}

	private static string TrimName(object v)
	{
		if (v == null)
		{
			return null;
		}
		string s;
		try
		{
			s = v.ToString();
		}
		catch
		{
			return null;
		}
		if (string.IsNullOrEmpty(s))
		{
			return null;
		}
		if (s.Length > 12)
		{
			s = s.Substring(0, 12) + "…";
		}
		return s;
	}

	private string LocalizedNameOf(Component handler)
	{
		try
		{
			object rid = Prop(Prop(handler, "UserRoomItemPlacementData"), "RoomItemId");
			if (rid == null)
			{
				return null;
			}
			object idv = Prop(rid, "Id");
			int id = 0;
			try
			{
				if (idv != null)
				{
					id = Convert.ToInt32(idv);
				}
			}
			catch
			{
			}
			if (id != 0 && _nameCache.TryGetValue(id, out var cached))
			{
				return cached;
			}
			object key = CallMethod(rid, "ToLocalizeTextKey", null);
			if (key == null)
			{
				return null;
			}
			object getter = NameGetter();
			if (getter == null)
			{
				return null;
			}
			string name = CallMethod(getter, "GetRoomItemNameLocalizeText", key) as string;
			if (id != 0 && !string.IsNullOrEmpty(name))
			{
				_nameCache[id] = name;
			}
			return name;
		}
		catch
		{
			return null;
		}
	}

	private object NameGetter()
	{
		if (_nameGetter != null)
		{
			return _nameGetter;
		}
		if (_nameGetterType == null)
		{
			_nameGetterType = FindType("RoomItemNameLocalizeTextGetter");
		}
		if (_nameGetterType == null)
		{
			return null;
		}
		try
		{
			Il2CppReferenceArray<UnityEngine.Object> arr = Resources.FindObjectsOfTypeAll(Il2CppType.From(_nameGetterType));
			if (arr != null)
			{
				for (int i = 0; i < arr.Length; i++)
				{
					Il2CppObjectBase ob = arr[i];
					if (ob != null)
					{
						try
						{
							_nameGetter = Activator.CreateInstance(_nameGetterType, ob.Pointer);
						}
						catch
						{
							_nameGetter = null;
						}
						if (_nameGetter != null)
						{
							break;
						}
					}
				}
			}
		}
		catch (Exception e)
		{
			Diag("name getter scan failed: " + e.Message);
		}
		return _nameGetter;
	}

	private static object CallMethod(object o, string namePart, object arg)
	{
		if (o == null)
		{
			return null;
		}
		try
		{
			MethodInfo[] methods = o.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo i in methods)
			{
				if (i.Name.IndexOf(namePart, StringComparison.Ordinal) < 0)
				{
					continue;
				}
				ParameterInfo[] ps = i.GetParameters();
				if (arg == null)
				{
					if (ps.Length == 0)
					{
						return i.Invoke(o, null);
					}
				}
				else if (ps.Length == 1)
				{
					return i.Invoke(o, new object[1] { arg });
				}
			}
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] call " + namePart + " failed: " + e.Message);
		}
		return null;
	}

	private bool ReadData(out Vector3 pos, out float rot)
	{
		pos = Vector3.zero;
		rot = 0f;
		if (_target == null || _targetData == null)
		{
			return false;
		}
		try
		{
			Type type = _targetData.GetType();
			PropertyInfo pp = type.GetProperty("PlacedPosition");
			PropertyInfo pr = type.GetProperty("PlacedRotation");
			if (pp == null || pr == null)
			{
				return false;
			}
			// d1: 游戏 PlacedPosition 类型是 Il2CppSystem.Nullable<Vector3>（Il2CppObjectBase 包装类），
			// 旧代码 (Vector3)v 必抛 InvalidCastException -> ReadData 永远 false 只能回退 transform。
			// 用三层读取：Vector3 / Nullable 包装(HasValue+Value) / 原生指针布局；都失败才回退 transform。
			pos = _target.transform.localPosition;
			try
			{
				object v = pp.GetValue(_targetData);
				Vector3 vv;
				if (v is Vector3)
				{
					pos = (Vector3)v;
				}
				else if (v != null)
				{
					object hv = Prop(v, "HasValue");
					bool has = hv == null || Convert.ToBoolean(hv);
					object inner = has ? Prop(v, "Value") : null;
					if (inner is Vector3)
					{
						pos = (Vector3)inner;
					}
					else if (has && TryReadPlacementPosRaw(out vv))
					{
						pos = vv;
					}
				}
				else if (TryReadPlacementPosRaw(out vv))
				{
					pos = vv;
				}
			}
			catch
			{
			}
			rot = (float)pr.GetValue(_targetData);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private void Apply(int axis)
	{
		if (!(_target == null))
		{
			if (!ReadData(out var pos, out var rot))
			{
				pos = _target.transform.localPosition;
				rot = _target.transform.localEulerAngles.y;
			}
			float v = ParseField(axis);
			switch (axis)
			{
			case 0:
				pos.x = v;
				break;
			case 1:
				pos.y = v;
				break;
			case 2:
				pos.z = v;
				break;
			default:
				rot = v;
				break;
			}
			WriteBack(pos, rot);
			SliderSync(axis, Current(axis, pos, rot), zone: false);
		}
	}

	private void Nudge(int axis, int dir)
	{
		CommitFocusedEdit();
		if (!(_target == null))
		{
			if (!ReadData(out var pos, out var rot))
			{
				pos = _target.transform.localPosition;
				rot = _target.transform.localEulerAngles.y;
			}
			float v = Current(axis, pos, rot) + (float)dir * _step;
			switch (axis)
			{
			case 0:
				pos.x = v;
				break;
			case 1:
				pos.y = v;
				break;
			case 2:
				pos.z = v;
				break;
			default:
				rot = v;
				break;
			}
			WriteBack(pos, rot);
			SliderSync(axis, v, zone: false);
		}
	}

	private static float Current(int axis, Vector3 pos, float rot)
	{
		return axis switch
		{
			0 => pos.x, 
			1 => pos.y, 
			2 => pos.z, 
			_ => rot, 
		};
	}

	private void WriteBack(Vector3 pos, float rot, bool refresh = true)
	{
		if (!WritingEnabled)
		{
			Diag("write BLOCKED (diagnostic build): pos=" + Fmt(pos) + " rotY=" + rot);
			return;
		}
		_target.transform.localPosition = pos;
		Vector3 ea = _target.transform.localEulerAngles;
		if (Mathf.Abs(Mathf.DeltaAngle(ea.y, rot)) > 0.001f)
		{
			ea.y = rot;
			_target.transform.localEulerAngles = ea;
		}
		if (_targetData != null)
		{
			try
			{
				Type dt = _targetData.GetType();
				SetNullable(dt.GetProperty("PlacedPosition"), pos);
				PropertyInfo pr = dt.GetProperty("PlacedRotation");
				if (pr != null)
				{
					pr.SetValue(_targetData, rot);
				}
				// d1: 写后按原生布局读回校验，不一致（Nullable<Vector3> 反射写未落盘）则原生直写兜底
				Vector3 back;
				if (!TryReadPlacementPosRaw(out back) || (back - pos).sqrMagnitude > 1e-6f)
				{
					WritePlacementPosRaw(pos);
				}
			}
			catch (Exception e)
			{
				MelonLogger.Warning("[ItemTransformUI] write placement data failed: " + e.Message);
				WritePlacementPosRaw(pos);
			}
		}
		if (refresh)
		{
			RefreshFromTarget();
		}
	}

	private void SetNullable(PropertyInfo p, Vector3 value)
	{
		if (p == null)
		{
			return;
		}
		try
		{
			object boxed = ((p.PropertyType == typeof(Vector3)) ? ((object)value) : Activator.CreateInstance(p.PropertyType, value));
			p.SetValue(_targetData, boxed);
		}
		catch
		{
			p.SetValue(_targetData, value);
		}
	}

	private float ParseField(int axis)
	{
		InputField f = _inputs[axis];
		if (f != null && float.TryParse(f.text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
		{
			return v;
		}
		if (ReadData(out var pos, out var rot))
		{
			return Current(axis, pos, rot);
		}
		return 0f;
	}

	private bool AnyFieldFocused()
	{
		for (int i = 0; i < _inputs.Length; i++)
		{
			if (_inputs[i] != null && _inputs[i].isFocused)
			{
				return true;
			}
		}
		return false;
	}

	private void RefreshFromTarget()
	{
		if (!(_target == null))
		{
			if (!ReadData(out var pos, out var rot))
			{
				pos = _target.transform.localPosition;
				rot = _target.transform.localEulerAngles.y;
			}
			SetField(0, pos.x);
			SetField(1, pos.y);
			SetField(2, pos.z);
			SetField(3, rot);
			RefreshScaleFields();
		}
	}

	private void SetField(int i, float v)
	{
		InputField f = _inputs[i];
		if (f != null && !f.isFocused)
		{
			f.text = v.ToString("0.###", CultureInfo.InvariantCulture);
		}
	}

	private Slider MakeScaleSlider(Transform parent)
	{
		GameObject go = NewUIObject("ScaleSlider", parent);
		Image bg = go.AddComponent<Image>();
		bg.sprite = RoundSprite();
		bg.type = Image.Type.Sliced;
		bg.color = ColField;
		GameObject gameObject = NewUIObject("Fill", go.transform);
		Image image = gameObject.AddComponent<Image>();
		image.sprite = RoundSprite();
		image.type = Image.Type.Sliced;
		image.color = ColAccent;
		image.raycastTarget = false;
		RectTransform frt = (RectTransform)gameObject.transform;
		frt.anchorMin = new Vector2(0.5f, 0.5f);
		frt.anchorMax = new Vector2(0.5f, 0.5f);
		frt.pivot = new Vector2(0.5f, 0.5f);
		frt.sizeDelta = new Vector2(0f, 10f);
		frt.anchoredPosition = Vector2.zero;
		GameObject gameObject2 = NewUIObject("Handle", go.transform);
		Image image2 = gameObject2.AddComponent<Image>();
		image2.sprite = RoundSprite();
		image2.type = Image.Type.Sliced;
		image2.color = new Color(0.86f, 0.93f, 1f, 1f);
		image2.raycastTarget = false;
		RectTransform hrt = (RectTransform)gameObject2.transform;
		hrt.sizeDelta = new Vector2(14f, 24f);
		Slider s = go.AddComponent<Slider>();
		s.targetGraphic = bg;
		s.fillRect = null;
		s.handleRect = hrt;
		s.direction = Slider.Direction.LeftToRight;
		s.wholeNumbers = false;
		s.minValue = 0f;
		s.maxValue = 1f;
		s.value = 0.5f;
		_sliderFills[s] = frt;
		UpdateFill(s, 0.5f);
		s.onValueChanged.AddListener((Action<float>)delegate(float v)
		{
			OnScaleSlider(v);
		});
		return s;
	}

	private bool EnsureScaleApi()
	{
		if (_scaleApiReady)
		{
			return true;
		}
		try
		{
			if (_scaleConstType == null)
			{
				_scaleConstType = FindType("RoomItemScaleConst");
			}
			if (_scaleConstType == null)
			{
				if (!_scaleWarned)
				{
					_scaleWarned = true;
					MelonLogger.Warning("[ItemTransformUI] RoomItemScaleConst not found; scale row disabled");
				}
				return false;
			}
			if (_scaleMapType == null)
			{
				_scaleMapType = FindType("RoomItemScaleSliderMapping");
			}
			FieldInfo fmin = _scaleConstType.GetField("Min", BindingFlags.Static | BindingFlags.Public);
			FieldInfo fmax = _scaleConstType.GetField("Max", BindingFlags.Static | BindingFlags.Public);
			FieldInfo fdef = _scaleConstType.GetField("Default", BindingFlags.Static | BindingFlags.Public);
			FieldInfo fstep = _scaleConstType.GetField("Step", BindingFlags.Static | BindingFlags.Public);
			float offMin = 0.5f;
			float offMax = 2f;
			if (fmin != null)
			{
				offMin = Convert.ToSingle(fmin.GetValue(null));
			}
			if (fmax != null)
			{
				offMax = Convert.ToSingle(fmax.GetValue(null));
			}
			_scaleOfficialMin = offMin;
			_scaleOfficialMax = offMax;
			float freeMin = ((_prefScaleMin != null) ? _prefScaleMin.Value : 0.1f);
			float freeMax = ((_prefScaleMax != null) ? _prefScaleMax.Value : 10f);
			_scaleMin = Mathf.Clamp(freeMin, 0.01f, 50f);
			_scaleMax = Mathf.Clamp(freeMax, _scaleMin + 0.01f, 50f);
			if (fdef != null)
			{
				_scaleDefault = Convert.ToSingle(fdef.GetValue(null));
			}
			if (fstep != null)
			{
				_scaleStep = Convert.ToSingle(fstep.GetValue(null));
			}
			if (_scaleDefault <= 0f)
			{
				_scaleDefault = 1f;
			}
			if (_scaleStep <= 0f)
			{
				_scaleStep = 0.05f;
			}
			_scaleClampMethod = _scaleConstType.GetMethod("Clamp", new Type[1] { typeof(float) });
			_scaleIsScalableMethod = _scaleConstType.GetMethod("IsScalable", new Type[1] { typeof(RoomItemPutType) });
			if (_scaleMapType != null)
			{
				_scaleToScaleMethod = _scaleMapType.GetMethod("ToScale", new Type[1] { typeof(float) });
				_scaleToSliderMethod = _scaleMapType.GetMethod("ToSliderValue", new Type[1] { typeof(float) });
			}
			_scaleApiReady = true;
			EnsureScaleClampPatch();
			LogMsg("[ItemTransformUI] scale api: official=" + _scaleOfficialMin.ToString("0.###") + ".." + _scaleOfficialMax.ToString("0.###") + " free=" + _scaleMin.ToString("0.###") + ".." + _scaleMax.ToString("0.###") + " default=" + _scaleDefault.ToString("0.###") + " step=" + _scaleStep.ToString("0.###") + " map=" + (_scaleToScaleMethod != null));
			return true;
		}
		catch
		{
			return false;
		}
	}

	private float ClampScale(float v)
	{
		return Mathf.Clamp(v, _scaleMin, _scaleMax);
	}

	private float FromSlider01(float s01)
	{
		float a = Mathf.Max(0.0001f, _scaleMin);
		float b = Mathf.Max(a + 0.0001f, _scaleMax);
		return Mathf.Clamp(a * Mathf.Pow(b / a, Mathf.Clamp01(s01)), _scaleMin, _scaleMax);
	}

	private float ToSlider01(float scale)
	{
		float a = Mathf.Max(0.0001f, _scaleMin);
		float b = Mathf.Max(a + 0.0001f, _scaleMax);
		if (scale <= a)
		{
			return 0f;
		}
		if (scale >= b)
		{
			return 1f;
		}
		return Mathf.Clamp01(Mathf.Log(scale / a) / Mathf.Log(b / a));
	}

	private bool ReadScale(out float v)
	{
		v = _scaleDefault;
		if (_target == null)
		{
			return false;
		}
		bool got = false;
		try
		{
			if (_targetData != null)
			{
				PropertyInfo p = _targetData.GetType().GetProperty("Scale");
				if (p != null)
				{
					object o = p.GetValue(_targetData);
					if (o != null)
					{
						v = Convert.ToSingle(o);
						got = true;
					}
				}
			}
		}
		catch
		{
		}
		if (got)
		{
			return true;
		}
		try
		{
			MethodInfo g = _target.GetType().GetMethod("GetPlacementScale", Type.EmptyTypes);
			if (g != null)
			{
				v = Convert.ToSingle(g.Invoke(_target, null));
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private bool IsOverscale(float v)
	{
		if (_scaleClampPatched)
		{
			return false;
		}
		if (!(v > _scaleOfficialMax + 0.0001f))
		{
			return v < _scaleOfficialMin - 0.0001f;
		}
		return true;
	}

	private void EnsureScaleClampPatch()
	{
		if (_scalePatchTried)
		{
			return;
		}
		_scalePatchTried = true;
		try
		{
			Type t = FindType("RoomItemScaleConst");
			if (!(t == null))
			{
				if (_harmony == null)
				{
					_harmony = new HarmonyLib.Harmony("com.xingmang.roomitemtransformui");
				}
				MethodInfo clamp = t.GetMethod("Clamp", new Type[1] { typeof(float) });
				if (clamp != null)
				{
					MethodInfo prefix = typeof(ItemTransformUIMod).GetMethod("ScaleClampPrefix", BindingFlags.Static | BindingFlags.NonPublic);
					_harmony.Patch(clamp, new HarmonyMethod(prefix));
					_scaleClampPatched = true;
				}
				LogMsg("[ItemTransformUI] scale clamp patch=" + _scaleClampPatched);
			}
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] scale clamp patch failed: " + e.Message);
		}
	}

	private static bool ScaleClampPrefix(float scale, ref float __result)
	{
		__result = Mathf.Clamp(scale, 0.01f, 50f);
		return false;
	}

	// ---- native "旋转君" speed slider: raise max + add numeric field ----

	private void EnsureRotateSpeedPatch()
	{
		if (_rotateSpeedPatched)
		{
			return;
		}
		float now = Time.realtimeSinceStartup;
		if (now < _rotateSpeedNextTry)
		{
			return;
		}
		_rotateSpeedNextTry = now + 2f;
		try
		{
			Type t = FindType("RoomItemAnimationRotateSpeedHandleObjectView");
			if (t == null)
			{
				return;
			}
			if (_harmony == null)
			{
				_harmony = new HarmonyLib.Harmony("com.xingmang.roomitemtransformui");
			}
			MethodInfo init = null;
			foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
			{
				if (m.Name == "InitView" && m.GetParameters().Length == 1)
				{
					init = m;
					break;
				}
			}
			if (init != null)
			{
				MethodInfo post = typeof(ItemTransformUIMod).GetMethod(
					nameof(RotateSpeedInitPostfix), BindingFlags.Static | BindingFlags.NonPublic);
				_harmony.Patch(init, postfix: new HarmonyMethod(post));
			}
			_rotateSpeedPatched = true;
			if (!_rotateLogOnce)
			{
				_rotateLogOnce = true;
				MelonLogger.Msg("[ItemTransformUI] rotator patch init=" + (init != null) + " type=" + t.Name);
			}

			try
			{
				var arr = Resources.FindObjectsOfTypeAll(Il2CppType.From(t));
				if (arr != null)
				{
					for (int i = 0; i < arr.Length; i++)
					{
						object v = arr[i];
						if (v != null) ApplyRotateSpeedMax(v);
					}
				}
			}
			catch { }
			LogMsg("[ItemTransformUI] rotator speed patch=" + (init != null));
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] rotator speed patch failed: " + e.Message);
		}
	}

	private static void RotateSpeedInitPostfix(object __instance)
	{
		try
		{
			if (_self != null && __instance != null) _self.ApplyRotateSpeedMax(__instance);
		}
		catch { }
	}

	private void ApplyRotateSpeedMax(object view)
	{
		try
		{
			float max = _prefRotateSpeedMax != null ? _prefRotateSpeedMax.Value : 2f;
			max = Mathf.Clamp(max, 0.2f, 50f);
			Type t = view.GetType();
			FieldInfo fmax = t.GetField("_maxRotationSpeed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			FieldInfo fmin = t.GetField("_minRotationSpeed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			if (fmax != null) fmax.SetValue(view, max);
			if (fmin != null) fmin.SetValue(view, 0f);
			SetupRotateInput(view);
		}
		catch { }
	}

	private void SetupRotateInput(object view)
	{
		if (view == null) return;
		_rotateSpeedView = view;
		if (_rotateSpeedInput != null) return;
		if (_font == null) _font = MakeFont();
		if (_font == null) return;
		Component c = view as Component;
		if (c == null) return;
		_rotateSpeedView = view;
		Transform parent = c.transform;
		Text nativeText = null;
		_rotateSpeedSlider = null;
		try
		{
			FieldInfo fs = view.GetType().GetField("_slider", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			if (fs != null) _rotateSpeedSlider = fs.GetValue(view) as Slider;
		}
		catch { }
		try
		{
			Transform speed = c.transform.Find("Layout/SpeedSlider");
			if (speed == null) speed = FindChildDeep(c.transform, "SpeedSlider");
			if (speed != null) parent = speed;
			if (_rotateSpeedSlider != null) parent = _rotateSpeedSlider.transform;
			Transform st = speed != null ? speed.Find("SliderObject/SliderText") : null;
			if (st == null) st = FindChildDeep(parent, "SliderText");
			if (st != null) nativeText = st.GetComponent<Text>();
		}
		catch { }

		_rotateSpeedInput = MakeInput(parent, delegate { ApplyRotateSpeedInput(); });
		RectTransform rt = (RectTransform)_rotateSpeedInput.transform;
		rt.anchorMin = new Vector2(0.5f, 0.5f);
		rt.anchorMax = new Vector2(0.5f, 0.5f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.anchoredPosition = new Vector2(0f, 28f);
		rt.sizeDelta = new Vector2(80f, 24f);
		try
		{
			LayoutElement le = _rotateSpeedInput.gameObject.AddComponent<LayoutElement>();
			le.ignoreLayout = true;
		}
		catch { }
		if (nativeText != null)
		{
			Text t = _rotateSpeedInput.textComponent;
			if (t != null)
			{
				t.font = nativeText.font;
				t.fontSize = nativeText.fontSize;
				t.color = nativeText.color;
				t.alignment = TextAnchor.MiddleCenter;
			}
			nativeText.enabled = false;
		}
		Image bg = _rotateSpeedInput.GetComponent<Image>();
		if (bg != null)
		{
			bg.color = new Color(0f, 0f, 0f, 0f);
			bg.raycastTarget = true;
		}
		_rotateSpeedInput.characterLimit = 8;
		MelonLogger.Msg("[ItemTransformUI] rotator input added nativeText=" + (nativeText != null)
			+ " parent=" + parent.name + " slider=" + (_rotateSpeedSlider != null)
			+ " value=" + (_rotateSpeedSlider != null ? _rotateSpeedSlider.value.ToString("0.###") : "-"));
		RefreshRotateSpeedText();
	}

	private static Transform FindChildDeep(Transform t, string name)
	{
		if (t == null) return null;
		if (t.name == name) return t;
		for (int i = 0; i < t.childCount; i++)
		{
			Transform r = FindChildDeep(t.GetChild(i), name);
			if (r != null) return r;
		}
		return null;
	}

	private void UpdateRotateInput()
	{
		if (_rotateSpeedView == null) return;
		if (_rotateSpeedInput == null)
		{
			SetupRotateInput(_rotateSpeedView);
			return;
		}
		if (!_rotateSpeedInput.isFocused) RefreshRotateSpeedText();
	}

	private bool ReadRotateSpeed(out float v)
	{
		v = 0f;
		if (_target != null)
		{
			try
			{
				MethodInfo g = _target.GetType().GetMethod("GetRotationSpeed", Type.EmptyTypes);
				if (g != null) { v = Convert.ToSingle(g.Invoke(_target, null)); return true; }
			}
			catch { }
		}
		if (_targetData != null)
		{
			try
			{
				PropertyInfo p = _targetData.GetType().GetProperty("RotationSpeed");
				if (p != null)
				{
					object o = p.GetValue(_targetData);
					if (o != null) { v = Convert.ToSingle(o); return true; }
				}
			}
			catch { }
		}
		if (_rotateSpeedSlider != null)
		{
			try
			{
				float max = 0.2f;
				try
				{
					FieldInfo fm = _rotateSpeedView != null
						? _rotateSpeedView.GetType().GetField("_maxRotationSpeed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
						: null;
					if (fm != null) max = Convert.ToSingle(fm.GetValue(_rotateSpeedView));
				}
				catch { }
				v = _rotateSpeedSlider.value * max;
				return true;
			}
			catch { }
		}
		if (_rotateSpeedView != null)
		{
			try
			{
				Type t = _rotateSpeedView.GetType();
				FieldInfo fs = t.GetField("_slider", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
				FieldInfo fm = t.GetField("_maxRotationSpeed", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
				Slider s = fs != null ? fs.GetValue(_rotateSpeedView) as Slider : null;
				float max = fm != null ? Convert.ToSingle(fm.GetValue(_rotateSpeedView)) : 0.2f;
				if (s != null) { v = s.value * max; return true; }
			}
			catch { }
		}
		return false;
	}

	private void RefreshRotateSpeedText()
	{
		if (_rotateSpeedInput == null || _rotateSpeedInput.isFocused) return;
		float v;
		if (ReadRotateSpeed(out v)) _rotateSpeedInput.text = v.ToString("0.###", CultureInfo.InvariantCulture);
	}

	private void ApplyRotateSpeedInput()
	{
		if (_rotateSpeedInput == null) return;
		float v;
		if (!float.TryParse(_rotateSpeedInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
		{
			RefreshRotateSpeedText();
			return;
		}
		WriteRotateSpeed(v);
	}

	private void WriteRotateSpeed(float v)
	{
		float max = _prefRotateSpeedMax != null ? _prefRotateSpeedMax.Value : 2f;
		v = Mathf.Clamp(v, -Mathf.Clamp(max, 0.2f, 50f), Mathf.Clamp(max, 0.2f, 50f));
		SetRotateSlider(v);
		if (_target == null) return;
		try
		{
			if (_targetData != null)
			{
				PropertyInfo p = _targetData.GetType().GetProperty("RotationSpeed");
				if (p != null) SetNullableFloat(p, v);
			}
			MethodInfo set = _target.GetType().GetMethod("SetRotationSpeed", new[] { typeof(float) });
			if (set != null) set.Invoke(_target, new object[] { v });
			if (_rotateSpeedView != null)
			{
				MethodInfo sync = _rotateSpeedView.GetType().GetMethod("SetSliderValueFromRotationSpeed",
					BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
				if (sync != null) sync.Invoke(_rotateSpeedView, new object[] { v });
			}
			RefreshRotateSpeedText();
			LogMsg("[ItemTransformUI] rotator speed -> " + v.ToString("0.###"));
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] rotator speed write failed: " + e.Message);
		}
	}

	private void SetRotateSlider(float v)
	{
		try
		{
			if (_rotateSpeedSlider == null) return;
			float max = _prefRotateSpeedMax != null ? _prefRotateSpeedMax.Value : 2f;
			if (max <= 0f) max = 0.2f;
			_rotateSpeedSlider.value = Mathf.Clamp01(Mathf.Abs(v) / max);
		}
		catch { }
	}

	private void ApplyLocalScale(float v)
	{
		try
		{
			_target.transform.localScale = new Vector3(v, v, v);
		}
		catch
		{
		}
	}

	private void CommitScale(float value, bool preview)
	{
		if (_target == null || !EnsureScaleApi())
		{
			return;
		}
		value = ClampScale(value);
		_scaleDragValue = value;
		try
		{
			if (preview)
			{
				if (IsOverscale(value))
				{
					ApplyLocalScale(value);
					UpdateScaleText(value);
					return;
				}
				MethodInfo pm = _target.GetType().GetMethod("PreviewScale", new Type[1] { typeof(float) });
				if (pm != null)
				{
					pm.Invoke(_target, new object[1] { value });
				}
				UpdateScaleText(value);
				return;
			}
			if (IsOverscale(value))
			{
				bool wrote = TryWriteScaleData(value);
				ApplyLocalScale(value);
				float od;
				bool oread = ReadScale(out od);
				LogMsg("[ItemTransformUI] overscale v=" + value.ToString("0.###") + " data=" + (oread ? od.ToString("0.###") : "null") + " wrote=" + wrote + " localScale=" + _target.transform.localScale.ToString());
				RefreshScaleFields();
				return;
			}
			MethodInfo set = FindScaleSetter(_target.GetType());
			if (set != null)
			{
				try
				{
					InvokeScaleValue(set, value);
				}
				catch (Exception ex)
				{
					MelonLogger.Warning("[ItemTransformUI] SetScale failed: " + ex.GetType().Name + ": " + ex.Message);
				}
			}
			TryWriteScaleData(value);
			MethodInfo apply = _target.GetType().GetMethod("ApplyScale", Type.EmptyTypes);
			if (apply != null)
			{
				apply.Invoke(_target, null);
			}
			float dbg;
			bool read = ReadScale(out dbg);
			if (!read || Mathf.Abs(dbg - value) > 0.001f)
			{
				TryWriteScaleData(value);
				if (apply != null)
				{
					apply.Invoke(_target, null);
				}
				read = ReadScale(out dbg);
			}
			float gp = -1f;
			try
			{
				MethodInfo g = _target.GetType().GetMethod("GetPlacementScale", Type.EmptyTypes);
				if (g != null)
				{
					gp = Convert.ToSingle(g.Invoke(_target, null));
				}
			}
			catch
			{
			}
			LogMsg("[ItemTransformUI] scale commit v=" + value.ToString("0.###") + " data=" + (read ? dbg.ToString("0.###") : "null") + " get=" + gp.ToString("0.###") + " localScale=" + _target.transform.localScale.ToString() + " set=" + (set != null) + " apply=" + (apply != null));
			RefreshScaleFields();
			Diag("scale -> " + value.ToString("0.###"));
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] scale write failed: " + e.Message);
		}
	}

	private static MethodInfo FindScaleSetter(Type t)
	{
		try
		{
			MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public);
			foreach (MethodInfo i in methods)
			{
				if (i.Name == "SetScale" && i.GetParameters().Length == 1)
				{
					return i;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private void InvokeScaleValue(MethodInfo m, float value)
	{
		Type pt = m.GetParameters()[0].ParameterType;
		object arg;
		if (pt == typeof(float))
		{
			arg = value;
		}
		else if (pt == typeof(float?))
		{
			arg = value;
		}
		else
		{
			try
			{
				arg = Activator.CreateInstance(pt, value);
			}
			catch
			{
				arg = value;
			}
		}
		LogMsg("[ItemTransformUI] SetScale param=" + pt.FullName + " arg=" + value.ToString("0.###"));
		m.Invoke(_target, new object[1] { arg });
	}

	private void SetNullableFloat(PropertyInfo p, float value)
	{
		if (p == null)
		{
			return;
		}
		try
		{
			object boxed = Activator.CreateInstance(p.PropertyType, value);
			p.SetValue(_targetData, boxed);
			return;
		}
		catch
		{
		}
		try
		{
			p.SetValue(_targetData, value);
		}
		catch
		{
			try
			{
				p.SetValue(_targetData, value);
			}
			catch
			{
			}
		}
	}

	private bool TryWriteScaleData(float value)
	{
		if (_targetData == null)
		{
			return false;
		}
		bool ok = false;
		try
		{
			Type type = _targetData.GetType();
			PropertyInfo p = type.GetProperty("Scale");
			if (p != null)
			{
				ok |= TrySetNullable(p, value);
			}
			FieldInfo bf = type.GetField("<Scale>k__BackingField", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (bf != null)
			{
				ok |= TrySetNullableField(bf, value);
			}
			FieldInfo f = type.GetField("Scale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (f != null)
			{
				ok |= TrySetNullableField(f, value);
			}
		}
		catch
		{
		}
		return ok;
	}

	private bool TrySetNullable(PropertyInfo p, float value)
	{
		try
		{
			p.SetValue(_targetData, MakeNullable(p.PropertyType, value));
			return true;
		}
		catch
		{
		}
		try
		{
			p.SetValue(_targetData, value);
			return true;
		}
		catch
		{
		}
		try
		{
			p.SetValue(_targetData, value);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private bool TrySetNullableField(FieldInfo f, float value)
	{
		try
		{
			f.SetValue(_targetData, MakeNullable(f.FieldType, value));
			return true;
		}
		catch
		{
		}
		try
		{
			f.SetValue(_targetData, value);
			return true;
		}
		catch
		{
		}
		try
		{
			f.SetValue(_targetData, value);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static object MakeNullable(Type t, float value)
	{
		try
		{
			if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Nullable<>))
			{
				return Activator.CreateInstance(t, value);
			}
		}
		catch
		{
		}
		return value;
	}

	private void UpdateScaleText(float v)
	{
		if (_scaleInput != null && !_scaleInput.isFocused)
		{
			_scaleInput.text = v.ToString("0.###", CultureInfo.InvariantCulture);
		}
	}

	private void RefreshScaleFields()
	{
		if (!(_scaleInput == null))
		{
			EnsureScaleApi();
			if (!ReadScale(out var v))
			{
				v = _scaleDefault;
			}
			UpdateScaleText(v);
			if (_scaleSlider != null && !_scaleDragging)
			{
				float s = ToSlider01(v);
				_suppressSlider = true;
				_scaleSlider.value = s;
				_suppressSlider = false;
				UpdateFill(_scaleSlider, s);
			}
			UpdateScaleInteractable();
		}
	}

	private void UpdateScaleInteractable()
	{
		bool hasField = false;
		string dataType = "null";
		try
		{
			if (_targetData != null)
			{
				dataType = _targetData.GetType().FullName;
				hasField = _targetData.GetType().GetProperty("Scale") != null;
			}
		}
		catch
		{
		}
		bool scalable = true;
		bool ok = _scaleAvailable && _target != null;
		if (ok && _scaleIsScalableMethod != null)
		{
			try
			{
				scalable = (bool)_scaleIsScalableMethod.Invoke(null, new object[1] { EffectivePutType() });
			}
			catch
			{
				scalable = true;
			}
			ok = scalable;
		}
		_scaleInteractable = ok;
		if (_scaleInput != null)
		{
			// Always true: the game's EventSystem also delivers keys and would double
			// every digit (5 -> 55). We feed this field manually in HandleFieldInput.
			_scaleInput.readOnly = true;
		}
		if (_scaleSlider != null)
		{
			_scaleSlider.interactable = ok;
		}
		if (_scaleMinus != null)
		{
			_scaleMinus.interactable = ok;
		}
		if (_scalePlus != null)
		{
			_scalePlus.interactable = ok;
		}
		IntPtr ptr = ((_target != null) ? Ptr(_target) : IntPtr.Zero);
		if (ptr != _scaleDiagPtr)
		{
			_scaleDiagPtr = ptr;
			LogMsg("[ItemTransformUI] scale diag: data=" + dataType + " hasScale=" + hasField + " available=" + _scaleAvailable + " scalable=" + scalable + " put=" + (ok ? EffectivePutType().ToString() : "-"));
		}
	}

	private void NudgeScale(int dir)
	{
		LogMsg("[ItemTransformUI] scale nudge dir=" + dir + " available=" + _scaleAvailable + " step=" + _scaleStep.ToString("0.###"));
		CommitFocusedEdit();
		if (_scaleAvailable && _scaleInteractable)
		{
			if (!ReadScale(out var v))
			{
				v = _scaleDefault;
			}
			float step = _scaleStep;
			if (Mathf.Abs(v) > _scaleOfficialMax)
			{
				step = Mathf.Max(step, Mathf.Abs(v) * 0.05f);
			}
			CommitScale(v + (float)dir * step, preview: false);
		}
	}

	private void ApplyScaleField()
	{
		if (_scaleInput == null || !_scaleInteractable)
		{
			return;
		}
		if (float.TryParse(_scaleInput.text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
		{
			CommitScale(v, preview: false);
		}
		else
		{
			RefreshScaleFields();
		}
	}

	private void OnScaleSlider(float s01)
	{
		if (!_suppressSlider && _scaleApiReady && _scaleAvailable && _scaleInteractable)
		{
			_scaleDragging = true;
			float v = FromSlider01(s01);
			UpdateFill(_scaleSlider, s01);
			UpdateScaleText(v);
			CommitScale(v, preview: true);
		}
	}

	private void HandleScaleRelease()
	{
		if (_scaleDragging)
		{
			bool pressed;
			try
			{
				pressed = ((Mouse.current == null) ? Input.GetMouseButton(0) : Mouse.current.leftButton.isPressed);
			}
			catch
			{
				pressed = false;
			}
			if (!pressed)
			{
				_scaleDragging = false;
				CommitScale(_scaleDragValue, preview: false);
			}
		}
	}

	private static string PutTypeLabel(RoomItemPutType t)
	{
		return t switch
		{
			RoomItemPutType.Floor => "地面", 
			RoomItemPutType.Wall => "墙面", 
			RoomItemPutType.Ceiling => "天花板", 
			RoomItemPutType.WallTexture => "墙面贴图", 
			RoomItemPutType.FloorTexture => "地面贴图", 
			RoomItemPutType.CeilingTexture => "天花板贴图", 
			RoomItemPutType.Environment => "环境", 
			RoomItemPutType.Door => "门", 
			RoomItemPutType.BGM => "BGM", 
			RoomItemPutType.Curtain => "窗帘", 
			_ => t.ToString(), 
		};
	}

	private static string PlacementIdOf(object handler)
	{
		if (handler == null)
		{
			return null;
		}
		try
		{
			object data = Prop(handler, "UserRoomItemPlacementData");
			if (data == null)
			{
				return null;
			}
			return Prop(Prop(data, "RoomItemPlacementId"), "Id")?.ToString();
		}
		catch
		{
			return null;
		}
	}

	private bool TryReadHandlerPutType(out RoomItemPutType t)
	{
		t = RoomItemPutType.Floor;
		if (_target == null)
		{
			return false;
		}
		try
		{
			object v = Prop(_target, "ItemPutType");
			if (v == null)
			{
				return false;
			}
			t = (RoomItemPutType)Enum.ToObject(typeof(RoomItemPutType), Convert.ToInt32(v));
			return true;
		}
		catch
		{
			return false;
		}
	}

	private RoomItemPutType EffectivePutType()
	{
		string id = PlacementIdOf(_target);
		if (id != null && _putTypeOverrides.TryGetValue(id, out var t))
		{
			return t;
		}
		if (TryReadHandlerPutType(out t))
		{
			return t;
		}
		return RoomItemPutType.Floor;
	}

	private RoomItemPutType OriginalPutType(string id)
	{
		if (id != null && _putTypeOriginals.TryGetValue(id, out var o))
		{
			return o;
		}
		if (TryReadHandlerPutType(out o))
		{
			if (id != null)
			{
				_putTypeOriginals[id] = o;
			}
			return o;
		}
		return RoomItemPutType.Floor;
	}

	private void RefreshPutTypeRow()
	{
		if (!(_putTypeText == null))
		{
			_putTypeText.text = PutTypeLabel(EffectivePutType());
		}
	}

	private void CyclePutType(int dir)
	{
		if (_target == null)
		{
			return;
		}
		string id = PlacementIdOf(_target);
		if (id == null)
		{
			Diag("putType: no placement id");
			return;
		}
		RoomItemPutType original = OriginalPutType(id);
		if (!_putTypeOverrides.TryGetValue(id, out var cur))
		{
			cur = original;
		}
		int i = PutTypes.Length;
		int idx = Array.IndexOf(PutTypes, cur);
		if (idx < 0)
		{
			idx = 0;
		}
		idx = ((idx + dir) % i + i) % i;
		RoomItemPutType nv = PutTypes[idx];
		if (nv == original)
		{
			_putTypeOverrides.Remove(id);
		}
		else
		{
			_putTypeOverrides[id] = nv;
		}
		if (_putTypeText != null)
		{
			_putTypeText.text = PutTypeLabel(nv);
		}
		Diag("putType " + id + " -> " + nv.ToString() + ((nv == original) ? " (original)" : ""));
	}

	private void EnsureUI()
	{
		if (_root != null)
		{
			return;
		}
		_root = new GameObject("RoomItemTransformUI");
		UnityEngine.Object.DontDestroyOnLoad(_root);
		Canvas canvas = _root.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 32000;
		CanvasScaler canvasScaler = _root.AddComponent<CanvasScaler>();
		canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
		_root.AddComponent<GraphicRaycaster>();
		if (EventSystem.current == null)
		{
			GameObject gameObject = new GameObject("RoomItemTransformUI_EventSystem");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			gameObject.AddComponent<EventSystem>();
			gameObject.AddComponent<StandaloneInputModule>();
		}
		_font = MakeFont();
		float px = -16f;
		float py = -16f;
		try
		{
			if (_prefX != null)
			{
				px = _prefX.Value;
			}
			if (_prefY != null)
			{
				py = _prefY.Value;
			}
		}
		catch
		{
		}
		_panel = NewUIObject("Panel", _root.transform);
		_panelRt = (RectTransform)_panel.transform;
		_panelRt.anchorMin = new Vector2(1f, 1f);
		_panelRt.anchorMax = new Vector2(1f, 1f);
		_panelRt.pivot = new Vector2(1f, 1f);
		_panelRt.anchoredPosition = new Vector2(px, py);
		try
		{
			if (_prefItemW != null)
			{
				_modeW[0] = _prefItemW.Value;
			}
			if (_prefItemH != null)
			{
				_modeH[0] = _prefItemH.Value;
			}
			if (_prefZoneW != null)
			{
				_modeW[1] = _prefZoneW.Value;
			}
			if (_prefZoneH != null)
			{
				_modeH[1] = _prefZoneH.Value;
			}
		}
		catch
		{
		}
		_panelW = Mathf.Max(_modeW[_mode], 420f);
		_panelH = Mathf.Max(_modeH[_mode], (_mode == 1) ? 396f : 426f);
		ApplyPanelSize();
		Image outline = MakeRounded("Outline", _panel.transform, ColOutline);
		_outlineRt = (RectTransform)outline.transform;
		PlaceFull(_outlineRt);
		Image body = MakeRounded("Body", _panel.transform, ColPanel);
		_bodyRt = (RectTransform)body.transform;
		PlaceFull(_bodyRt);
		_bodyRt.offsetMin = new Vector2(2f, 2f);
		_bodyRt.offsetMax = new Vector2(-2f, -2f);
		GameObject gameObject2 = NewUIObject("Resize", _panel.transform);
		RectTransform obj3 = (RectTransform)gameObject2.transform;
		obj3.anchorMin = new Vector2(1f, 0f);
		obj3.anchorMax = new Vector2(1f, 0f);
		obj3.pivot = new Vector2(1f, 0f);
		obj3.anchoredPosition = new Vector2(-4f, 4f);
		obj3.sizeDelta = new Vector2(18f, 18f);
		Image image = gameObject2.AddComponent<Image>();
		image.sprite = RoundSprite();
		image.type = Image.Type.Sliced;
		image.color = new Color(0.23f, 0.55f, 0.86f, 0.5f);
		image.raycastTarget = false;
		_title = MakeText("Title", _panel.transform, "物品位置调整", 15, TextAnchor.MiddleLeft, Color.white);
		_titleRt = (RectTransform)_title.transform;
		PlaceStretchTop(_titleRt, 14f, 152f, 6f, 28f);
		_sub = MakeText("Sub", _panel.transform, "", 12, TextAnchor.MiddleLeft, ColLabel);
		Place((RectTransform)_sub.transform, 14f, 32f, 392f, 18f);
		_modeButtons[0] = MakeButton("物品", _panel.transform, delegate
		{
			SetMode(0);
		});
		Place((RectTransform)_modeButtons[0].transform, 202f, 4f, 62f, 24f);
		_modeButtons[1] = MakeButton("放置区", _panel.transform, delegate
		{
			SetMode(1);
		});
		Place((RectTransform)_modeButtons[1].transform, 268f, 4f, 68f, 24f);
		BuildItemGroup();
		BuildZoneGroup();
		SetShowZone(_showZone);
		SetMode(_mode);
	}

	private void BuildItemGroup()
	{
		_itemGroup = NewUIObject("ItemGroup", _panel.transform);
		PlaceFull((RectTransform)_itemGroup.transform);
		for (int j = 0; j < 4; j++)
		{
			float y = 52f + (float)j * 36f;
			Place((RectTransform)MakeText("L" + j, _itemGroup.transform, RowLabels[j], 13, TextAnchor.MiddleLeft, ColLabel).transform, 14f, y, 70f, 30f);
			int axis = j;
			Button minus = MakeButton("-", _itemGroup.transform, delegate
			{
				Nudge(axis, -1);
			});
			Place((RectTransform)minus.transform, 90f, y, 30f, 30f);
			_inputs[j] = MakeInput(_itemGroup.transform, delegate
			{
				Apply(axis);
			});
			Place((RectTransform)_inputs[j].transform, 126f, y, 120f, 30f);
			Button plus = MakeButton("+", _itemGroup.transform, delegate
			{
				Nudge(axis, 1);
			});
			Place((RectTransform)plus.transform, 252f, y, 30f, 30f);
			_itemSliders[j] = MakeSlider(_itemGroup.transform, axis, zone: false);
			Place((RectTransform)_itemSliders[j].transform, 288f, y + 7f, 118f, 16f);
			if (!WritingEnabled)
			{
				minus.interactable = false;
				plus.interactable = false;
				_inputs[j].readOnly = true;
			}
		}
		Text putLbl = MakeText("PutLbl", _itemGroup.transform, "放置", 13, TextAnchor.MiddleLeft, ColLabel);
		Image putBg = MakeRounded("PutBg", _itemGroup.transform, ColField);
		_putTypeText = MakeText("PutVal", putBg.transform, "-", 13, TextAnchor.MiddleCenter, Color.white);
		RectTransform obj = (RectTransform)_putTypeText.transform;
		obj.anchorMin = Vector2.zero;
		obj.anchorMax = Vector2.one;
		obj.offsetMin = Vector2.zero;
		obj.offsetMax = Vector2.zero;
		Button putPrev = MakeButton("<", _itemGroup.transform, delegate
		{
			CyclePutType(-1);
		});
		Button putNext = MakeButton(">", _itemGroup.transform, delegate
		{
			CyclePutType(1);
		});
		Text stepLbl = MakeText("StepLbl", _itemGroup.transform, "步长", 13, TextAnchor.MiddleLeft, ColLabel);
		_stepInput = MakeInput(_itemGroup.transform, delegate
		{
			ApplyStep(zone: false);
		});
		_stepInput.text = "0.1";
		float sy = 196f;
		Place((RectTransform)MakeText("ScaleLbl", _itemGroup.transform, "大小", 13, TextAnchor.MiddleLeft, ColLabel).transform, 14f, sy, 70f, 30f);
		Button scaleMinus = MakeButton("-", _itemGroup.transform, delegate
		{
			NudgeScale(-1);
		});
		Place((RectTransform)scaleMinus.transform, 90f, sy, 30f, 30f);
		_scaleMinus = scaleMinus;
		_scaleInput = MakeInput(_itemGroup.transform, delegate
		{
			ApplyScaleField();
		});
		Place((RectTransform)_scaleInput.transform, 126f, sy, 120f, 30f);
		Button scalePlus = MakeButton("+", _itemGroup.transform, delegate
		{
			NudgeScale(1);
		});
		Place((RectTransform)scalePlus.transform, 252f, sy, 30f, 30f);
		_scalePlus = scalePlus;
		_scaleSlider = MakeScaleSlider(_itemGroup.transform);
		Place((RectTransform)_scaleSlider.transform, 288f, sy + 7f, 118f, 16f);
		_itemPickItem = MakeDropdown("ItemPickItem", _itemGroup.transform, delegate(int i)
		{
			SelectItemByIndex(i);
		});
		_itemFlow.Clear();
		_itemFlow.Add(new FlowItem
		{
			Rt = (RectTransform)putLbl.transform,
			W = 70f,
			Group = 0
		});
		_itemFlow.Add(new FlowItem
		{
			Rt = (RectTransform)putPrev.transform,
			W = 30f,
			Group = 0
		});
		_itemFlow.Add(new FlowItem
		{
			Rt = (RectTransform)putBg.transform,
			W = 120f,
			Group = 0
		});
		_itemFlow.Add(new FlowItem
		{
			Rt = (RectTransform)putNext.transform,
			W = 30f,
			Group = 0
		});
		_itemFlow.Add(new FlowItem
		{
			Rt = (RectTransform)stepLbl.transform,
			W = 70f,
			Rt2 = (RectTransform)_stepInput.transform,
			W2 = 120f,
			Group = 1
		});
		_itemFlow.Add(new FlowItem
		{
			Rt = (RectTransform)_itemPickItem.Root.transform,
			W = 120f,
			Group = 2,
			Drop = _itemPickItem
		});
		Button reset = MakeButton("重置", _itemGroup.transform, delegate
		{
			ResetValues();
		});
		PlaceBottomLeft((RectTransform)reset.transform, 14f, 22f, 96f, 34f);
		if (!WritingEnabled)
		{
			reset.interactable = false;
		}
		PlaceBottomLeft((RectTransform)MakeButton("复制坐标", _itemGroup.transform, delegate
		{
			CopyPosition();
		}).transform, 116f, 22f, 96f, 34f);
		PlaceBottomLeft((RectTransform)MakeButton("粘贴坐标", _itemGroup.transform, delegate
		{
			PastePosition();
		}).transform, 218f, 22f, 96f, 34f);
		PlaceBottomLeft((RectTransform)MakeButton("关闭", _itemGroup.transform, delegate
		{
			ClosePanel();
		}).transform, 320f, 22f, 86f, 34f);
	}

	private void BuildZoneGroup()
	{
		_zoneGroup = NewUIObject("ZoneGroup", _panel.transform);
		PlaceFull((RectTransform)_zoneGroup.transform);
		for (int j = 0; j < 6; j++)
		{
			float y = 52f + (float)j * 36f;
			_zoneLabelTexts[j] = MakeText("ZL" + j, _zoneGroup.transform, ZoneLabelsTransform[j], 13, TextAnchor.MiddleLeft, ColLabel);
			Place((RectTransform)_zoneLabelTexts[j].transform, 14f, y, 70f, 30f);
			int axis = j;
			Place((RectTransform)MakeButton("-", _zoneGroup.transform, delegate
			{
				NudgeZone(axis, -1);
			}).transform, 90f, y, 30f, 30f);
			_zoneInputs[j] = MakeInput(_zoneGroup.transform, delegate
			{
				ApplyZone(axis);
			});
			Place((RectTransform)_zoneInputs[j].transform, 126f, y, 120f, 30f);
			Place((RectTransform)MakeButton("+", _zoneGroup.transform, delegate
			{
				NudgeZone(axis, 1);
			}).transform, 252f, y, 30f, 30f);
			_zoneSliders[j] = MakeSlider(_zoneGroup.transform, axis, zone: true);
			Place((RectTransform)_zoneSliders[j].transform, 288f, y + 7f, 118f, 16f);
		}
		_itemPick = MakeDropdown("ItemPick", _zoneGroup.transform, delegate(int i)
		{
			SelectItemByIndex(i);
		});
		_zonePick = MakeDropdown("ZonePick", _zoneGroup.transform, delegate(int i)
		{
			SelectZone(i);
		});
		_zoneTypePick = MakeDropdown("ZoneTypePick", _zoneGroup.transform, delegate(int i)
		{
			SetZonePlaceType(PutTypeFaces[i]);
		});
		Text stepLbl = MakeText("ZStepLbl", _zoneGroup.transform, "步长", 13, TextAnchor.MiddleLeft, ColLabel);
		_zoneStepInput = MakeInput(_zoneGroup.transform, delegate
		{
			ApplyStep(zone: true);
		});
		_zoneStepInput.text = "0.1";
		_zoneFlow.Clear();
		_zoneFlow.Add(new FlowItem
		{
			Rt = (RectTransform)_itemPick.Root.transform,
			W = 120f,
			Group = 0,
			Drop = _itemPick
		});
		_zoneFlow.Add(new FlowItem
		{
			Rt = (RectTransform)_zonePick.Root.transform,
			W = 120f,
			Group = 1,
			Drop = _zonePick
		});
		_zoneFlow.Add(new FlowItem
		{
			Rt = (RectTransform)_zoneTypePick.Root.transform,
			W = 140f,
			Group = 2,
			Drop = _zoneTypePick
		});
		_zoneFlow.Add(new FlowItem
		{
			Rt = (RectTransform)stepLbl.transform,
			W = 70f,
			Rt2 = (RectTransform)_zoneStepInput.transform,
			W2 = 120f,
			Group = 3
		});
		PlaceBottomLeft((RectTransform)MakeButton("重置区域", _zoneGroup.transform, delegate
		{
			ResetZone();
		}).transform, 14f, 14f, 80f, 34f);
		_showZoneButton = MakeButton("显示范围", _zoneGroup.transform, delegate
		{
			SetShowZone(!_showZone);
		});
		PlaceBottomLeft((RectTransform)_showZoneButton.transform, 100f, 14f, 80f, 34f);
		PlaceBottomLeft((RectTransform)MakeButton("复制坐标", _zoneGroup.transform, delegate
		{
			CopyPosition();
		}).transform, 186f, 14f, 80f, 34f);
		PlaceBottomLeft((RectTransform)MakeButton("粘贴坐标", _zoneGroup.transform, delegate
		{
			PastePosition();
		}).transform, 272f, 14f, 80f, 34f);
		PlaceBottomLeft((RectTransform)MakeButton("关闭", _zoneGroup.transform, delegate
		{
			ClosePanel();
		}).transform, 358f, 14f, 48f, 34f);
	}

	private bool ReadZoneValue(int axis, out float v)
	{
		v = 0f;
		if (_zoneTarget == null)
		{
			return false;
		}
		Transform t = _zoneTarget.transform;
		v = ZoneValue(axis, t.localPosition, t.localScale);
		return true;
	}

	private void WriteZoneValue(int axis, float v)
	{
		if (!(_zoneTarget == null))
		{
			Transform transform = _zoneTarget.transform;
			Vector3 p = transform.localPosition;
			Vector3 s = transform.localScale;
			SetZoneValue(axis, ref p, ref s, v);
			transform.localPosition = p;
			transform.localScale = s;
		}
	}

	private void SetMode(int mode)
	{
		CommitFocusedEdit();
		_mode = mode;
		CloseDropdowns();
		if (_itemGroup != null)
		{
			_itemGroup.SetActive(mode == 0);
		}
		if (_zoneGroup != null)
		{
			_zoneGroup.SetActive(mode == 1);
		}
		float minH = ((mode == 1) ? 396f : 426f);
		_panelW = Mathf.Max(_modeW[mode], 420f);
		_panelH = Mathf.Max(_modeH[mode], minH);
		ApplyPanelSize();
		if (mode == 1)
		{
			CollectZones();
			SelectZone(_zoneIndex);
		}
		else
		{
			RefreshFromTarget();
			RefreshPutTypeRow();
		}
		RefreshItemDropdown();
		UpdateZoneVisual();
		SyncSliders(recenter: true);
		UpdateModeVisuals();
		UpdateTitle();
	}

	private void ApplyPanelSize()
	{
		if (_panelRt != null)
		{
			_panelRt.sizeDelta = new Vector2(_panelW, _panelH);
		}
		LayoutItemFlow();
		LayoutZoneFlow();
	}

	private void LayoutItemFlow()
	{
		LayoutFlow(_itemFlow, 14f, 236f);
	}

	private void LayoutZoneFlow()
	{
		LayoutFlow(_zoneFlow, 14f, 268f);
	}

	private void LayoutFlow(List<FlowItem> items, float startX, float startY)
	{
		if (items == null || items.Count == 0)
		{
			return;
		}
		float maxX = _panelW - 14f;
		bool rightMode = maxX - 420f >= 130f;
		List<int> gs = new List<int>();
		List<int> ge = new List<int>();
		List<float> gw = new List<float>();
		int l = items.Count;
		int i = 0;
		while (i < l)
		{
			if (items[i] == null)
			{
				i++;
				continue;
			}
			int g = items[i].Group;
			int s = i;
			float tot = 0f;
			for (; i < l && items[i] != null && items[i].Group == g; i++)
			{
				FlowItem it3 = items[i];
				tot += it3.W + ((it3.Rt2 != null) ? (6f + it3.W2) : 0f) + 6f;
			}
			gs.Add(s);
			ge.Add(i);
			gw.Add(tot - 6f);
		}
		int topCount = 0;
		float x = 420f;
		if (rightMode)
		{
			for (int gi2 = 0; gi2 < gs.Count && x + gw[gi2] <= maxX; gi2++)
			{
				topCount++;
				x += gw[gi2] + 6f;
			}
		}
		float tx = 420f;
		float bx = startX;
		float by = startY;
		bool bottomPlaced = false;
		for (int gi = 0; gi < gs.Count; gi++)
		{
			if (gi < topCount)
			{
				float px = tx;
				for (int j = gs[gi]; j < ge[gi]; j++)
				{
					FlowItem it = items[j];
					if (it != null && !(it.Rt == null))
					{
						float total = it.W + ((it.Rt2 != null) ? (6f + it.W2) : 0f);
						Place(it.Rt, px, 52f, it.W, 30f);
						if (it.Rt2 != null)
						{
							Place(it.Rt2, px + it.W + 6f, 52f, it.W2, 30f);
						}
						if (it.Drop != null)
						{
							it.Drop.TopY = 52f;
							it.Drop.Right = _panelW - (px + it.W);
						}
						px += total + 6f;
					}
				}
				tx += gw[gi] + 6f;
				continue;
			}
			if (bottomPlaced && bx + gw[gi] > maxX)
			{
				bx = startX;
				by += 36f;
			}
			for (int k = gs[gi]; k < ge[gi]; k++)
			{
				FlowItem it2 = items[k];
				if (it2 != null && !(it2.Rt == null))
				{
					float total2 = it2.W + ((it2.Rt2 != null) ? (6f + it2.W2) : 0f);
					Place(it2.Rt, bx, by, it2.W, 30f);
					if (it2.Rt2 != null)
					{
						Place(it2.Rt2, bx + it2.W + 6f, by, it2.W2, 30f);
					}
					if (it2.Drop != null)
					{
						it2.Drop.TopY = by;
						it2.Drop.Right = _panelW - (bx + it2.W);
					}
					bx += total2 + 6f;
					bottomPlaced = true;
				}
			}
		}
	}

	private Image BtnImage(Component c)
	{
		if (c == null)
		{
			return null;
		}
		Button b = c as Button;
		if (b != null && _buttonImgs.TryGetValue(b, out var img))
		{
			return img;
		}
		try
		{
			return c.GetComponent<Image>();
		}
		catch
		{
		}
		return null;
	}

	private void UpdateModeVisuals()
	{
		if (_itemGroup != null && _itemGroup.activeSelf)
		{
			if (_mode != 0)
			{
				_mode = 0;
			}
		}
		else if (_zoneGroup != null && _zoneGroup.activeSelf && _mode != 1)
		{
			_mode = 1;
		}
		int key = _mode;
		if (_itemGroup != null && _itemGroup.activeSelf)
		{
			key |= 0x100;
		}
		if (_zoneGroup != null && _zoneGroup.activeSelf)
		{
			key |= 0x200;
		}
		if (key == _visualKey)
		{
			return;
		}
		_visualKey = key;
		for (int i = 0; i < _modeButtons.Length; i++)
		{
			if (!(_modeButtons[i] == null))
			{
				Image img = BtnImage(_modeButtons[i]);
				if (img != null)
				{
					img.color = ((i == _mode) ? ColAccent : ColButton);
				}
			}
		}
		if (_loggedMode != _mode)
		{
			_loggedMode = _mode;
			Diag("tabs: mode=" + _mode + " itemImg=" + (BtnImage(_modeButtons[0]) != null) + " zoneImg=" + (BtnImage(_modeButtons[1]) != null));
		}
	}

	private void UpdateTitle()
	{
		if (_title == null)
		{
			return;
		}
		string prefix = (WritingEnabled ? "" : "[只读] ");
		if (_mode == 0)
		{
			_title.text = prefix + "物品位置调整";
			if (_sub != null)
			{
				_sub.text = ((_target != null) ? Trunc(ItemName(_target), 40) : "");
			}
			return;
		}
		string zn = ((_zoneTarget != null) ? RoomPlaceZoneIdOf(_zoneTarget) : "-");
		_title.text = prefix + "放置区 " + ((_zones.Count == 0) ? "（无）" : (_zoneIndex + 1 + "/" + _zones.Count + " " + zn));
		string who = "";
		if (_zoneIndex >= 0 && _zoneIndex < _zoneOwners.Count)
		{
			who = Trunc(_zoneOwners[_zoneIndex], 32);
		}
		if (_sub != null)
		{
			_sub.text = who;
		}
	}

	private static string RoomPlaceZoneIdOf(Component zone)
	{
		object v = Prop(Prop(zone, "RoomPlaceZoneId"), "Id");
		if (v != null)
		{
			return v.ToString();
		}
		return "?";
	}

	private static BoxCollider ZoneCollider(Component zone)
	{
		if (zone == null)
		{
			return null;
		}
		try
		{
			BoxCollider bc = Prop(zone, "RoomPlaceZoneBoxCollider") as BoxCollider;
			if (bc != null)
			{
				return bc;
			}
		}
		catch
		{
		}
		try
		{
			return zone.GetComponentInChildren<BoxCollider>(includeInactive: true);
		}
		catch
		{
		}
		return null;
	}

	private Component NearestOwner(Transform t)
	{
		while (t != null)
		{
			try
			{
				Component c = t.GetComponent(Il2CppType.From(_handlerType));
				if (c != null)
				{
					return c;
				}
			}
			catch
			{
			}
			t = t.parent;
		}
		return null;
	}

	private static IntPtr Ptr(Component c)
	{
		try
		{
			return c?.Pointer ?? IntPtr.Zero;
		}
		catch
		{
			return IntPtr.Zero;
		}
	}

	private void CollectZones()
	{
		_zones.Clear();
		_zoneOwners.Clear();
		_zoneTarget = null;
		bool keepIndex = _target != null && _collectedFor != IntPtr.Zero && Ptr(_target) == _collectedFor;
		if (_target == null)
		{
			return;
		}
		if (_zoneType == null)
		{
			Diag("zone: RoomPlaceZoneObjectInfo not found");
			return;
		}
		try
		{
			List<Component> raw = new List<Component>();
			HashSet<IntPtr> seen = new HashSet<IntPtr>();
			HashSet<IntPtr> chain = new HashSet<IntPtr>();
			Transform t = _target.transform;
			int guard = 0;
			while (t != null && guard < 64)
			{
				Component owner = null;
				try
				{
					owner = t.GetComponent(Il2CppType.From(_handlerType));
				}
				catch
				{
				}
				if (owner != null)
				{
					chain.Add(Ptr(owner));
					Component[] comps = null;
					try
					{
						comps = t.GetComponentsInChildren(Il2CppType.From(_zoneType), includeInactive: true);
					}
					catch
					{
					}
					int added = 0;
					if (comps != null)
					{
						Component[] array = comps;
						foreach (Component c in array)
						{
							if (c == null)
							{
								continue;
							}
							IntPtr cp = Ptr(c);
							if (!(cp == IntPtr.Zero) && seen.Add(cp))
							{
								Component r = Retype(c, _zoneType);
								if (!(r == null))
								{
									raw.Add(r);
									added++;
								}
							}
						}
					}
					Diag("zone: chain " + t.name + " +" + added + " -> total " + raw.Count);
				}
				t = t.parent;
				guard++;
			}
			IntPtr targetPtr = Ptr(_target);
			int j = raw.Count;
			for (int i = 0; i < j; i++)
			{
				Component z = raw[i];
				Component own = NearestOwner(z.transform);
				if (!(own == null) && !(Ptr(own) != targetPtr))
				{
					_zones.Add(z);
					_zoneOwners.Add(own.gameObject.name);
				}
			}
			if (!keepIndex)
			{
				_zoneIndex = 0;
				_collectedFor = targetPtr;
			}
			if (_zoneIndex >= _zones.Count)
			{
				_zoneIndex = Mathf.Max(0, _zones.Count - 1);
			}
			Diag("zone: found " + _zones.Count + " own zone(s), idx=" + _zoneIndex);
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] zone scan failed: " + e.Message);
		}
	}

	private int HandlerDepth(Transform tr)
	{
		int d = 0;
		int g = 0;
		while (tr != null && g < 64)
		{
			try
			{
				if (tr.GetComponent(Il2CppType.From(_handlerType)) != null)
				{
					d++;
				}
			}
			catch
			{
			}
			tr = tr.parent;
			g++;
		}
		return d;
	}

	private void SelectZone(int index)
	{
		CommitFocusedEdit();
		if (_zones.Count == 0)
		{
			_zoneTarget = null;
			RefreshZone();
			UpdateTitle();
			RefreshZoneDropdowns();
			return;
		}
		if (index < 0)
		{
			index = 0;
		}
		if (index >= _zones.Count)
		{
			index = _zones.Count - 1;
		}
		_zoneIndex = index;
		_zoneTarget = _zones[index];
		BoxCollider bc = ZoneCollider(_zoneTarget);
		if (bc != null)
		{
			_zoneInitCenter = bc.center;
			_zoneInitSize = bc.size;
		}
		_zoneInitPos = _zoneTarget.transform.localPosition;
		_zoneInitScale = _zoneTarget.transform.localScale;
		RefreshZone();
		UpdateTitle();
		UpdateZoneVisual();
		Diag("zone select: " + RoomPlaceZoneIdOf(_zoneTarget) + "  center=" + Fmt(_zoneInitCenter) + " size=" + Fmt(_zoneInitSize));
		RefreshZoneDropdowns();
	}

	private void RefreshZone()
	{
		for (int i = 0; i < 6; i++)
		{
			SetZoneField(i, ReadZoneValue(i, out var v) ? v : 0f);
		}
	}

	private void SetZoneField(int i, float v)
	{
		InputField f = _zoneInputs[i];
		if (f != null && !f.isFocused)
		{
			f.text = v.ToString("0.###", CultureInfo.InvariantCulture);
		}
	}

	private static float ZoneValue(int axis, Vector3 c, Vector3 s)
	{
		return axis switch
		{
			0 => c.x, 
			1 => c.y, 
			2 => c.z, 
			3 => s.x, 
			4 => s.y, 
			_ => s.z, 
		};
	}

	private static void SetZoneValue(int axis, ref Vector3 c, ref Vector3 s, float v)
	{
		switch (axis)
		{
		case 0:
			c.x = v;
			break;
		case 1:
			c.y = v;
			break;
		case 2:
			c.z = v;
			break;
		case 3:
			s.x = v;
			break;
		case 4:
			s.y = v;
			break;
		default:
			s.z = v;
			break;
		}
	}

	private void ApplyZone(int axis)
	{
		if (_zoneTarget == null)
		{
			return;
		}
		if (!ReadZoneValue(axis, out var v))
		{
			Diag("zone: value not readable");
			return;
		}
		InputField f = _zoneInputs[axis];
		if (f != null && float.TryParse(f.text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
		{
			v = parsed;
		}
		WriteZoneValue(axis, v);
		RefreshZone();
		Diag("zone set: " + CurrentZoneLabel(axis) + " = " + v);
		SliderSync(axis, v, zone: true);
	}

	private void NudgeZone(int axis, int dir)
	{
		CommitFocusedEdit();
		if (ReadZoneValue(axis, out var v))
		{
			float nv = v + (float)dir * _step;
			WriteZoneValue(axis, nv);
			RefreshZone();
			SliderSync(axis, nv, zone: true);
		}
	}

	private string CurrentZoneLabel(int axis)
	{
		if (axis < 0 || axis >= ZoneLabelsTransform.Length)
		{
			return "?";
		}
		return ZoneLabelsTransform[axis];
	}

	private void ResetZone()
	{
		CommitFocusedEdit();
		if (!(_zoneTarget == null))
		{
			BoxCollider bc = ZoneCollider(_zoneTarget);
			if (bc != null)
			{
				bc.center = _zoneInitCenter;
				bc.size = _zoneInitSize;
			}
			Transform transform = _zoneTarget.transform;
			transform.localPosition = _zoneInitPos;
			transform.localScale = _zoneInitScale;
			RefreshZone();
			Diag("zone reset");
		}
	}

	private Slider MakeSlider(Transform parent, int axis, bool zone)
	{
		GameObject go = NewUIObject("Slider", parent);
		Image bg = go.AddComponent<Image>();
		bg.sprite = RoundSprite();
		bg.type = Image.Type.Sliced;
		bg.color = ColField;
		GameObject gameObject = NewUIObject("Fill", go.transform);
		Image image = gameObject.AddComponent<Image>();
		image.sprite = RoundSprite();
		image.type = Image.Type.Sliced;
		image.color = ColAccent;
		image.raycastTarget = false;
		RectTransform frt = (RectTransform)gameObject.transform;
		frt.anchorMin = new Vector2(0.5f, 0.5f);
		frt.anchorMax = new Vector2(0.5f, 0.5f);
		frt.pivot = new Vector2(0.5f, 0.5f);
		frt.sizeDelta = new Vector2(0f, 10f);
		frt.anchoredPosition = Vector2.zero;
		GameObject gameObject2 = NewUIObject("Handle", go.transform);
		Image image2 = gameObject2.AddComponent<Image>();
		image2.sprite = RoundSprite();
		image2.type = Image.Type.Sliced;
		image2.color = new Color(0.86f, 0.93f, 1f, 1f);
		image2.raycastTarget = false;
		RectTransform hrt = (RectTransform)gameObject2.transform;
		hrt.sizeDelta = new Vector2(14f, 24f);
		Slider s = go.AddComponent<Slider>();
		s.targetGraphic = bg;
		s.fillRect = null;
		s.handleRect = hrt;
		s.direction = Slider.Direction.LeftToRight;
		s.wholeNumbers = false;
		s.minValue = 0f;
		s.maxValue = 1f;
		s.value = 0.5f;
		_sliderFills[s] = frt;
		UpdateFill(s, 0.5f);
		s.onValueChanged.AddListener((Action<float>)delegate(float v)
		{
			OnSliderValue(s, axis, zone, v);
		});
		return s;
	}

	private void UpdateFill(Slider s, float v01)
	{
		if (!(s == null) && _sliderFills.TryGetValue(s, out var f) && !(f == null))
		{
			RectTransform trt = s.transform as RectTransform;
			float w = ((trt != null) ? (trt.rect.width - 6f) : 100f);
			if (w < 4f)
			{
				w = 100f;
			}
			float half = Mathf.Abs(v01 - 0.5f) * w;
			f.sizeDelta = new Vector2(half, f.sizeDelta.y);
			float dir = ((v01 >= 0.5f) ? 1f : (-1f));
			f.anchoredPosition = new Vector2(dir * half * 0.5f, 0f);
		}
	}

	private bool ReadAxisValue(bool zone, int axis, out float v)
	{
		if (zone)
		{
			return ReadZoneValue(axis, out v);
		}
		return ReadItemValue(axis, out v);
	}

	private void OnSliderValue(Slider s, int axis, bool zone, float v01)
	{
		if (!_suppressSlider)
		{
			if (_activeSlider != s)
			{
				_activeSlider = s;
				_dragAxis = axis;
				_dragWasZone = zone;
			}
			UpdateFill(s, v01);
		}
	}

	private void HandleSliderStep()
	{
		if (_activeSlider == null)
		{
			return;
		}
		float v = _activeSlider.value;
		float off = v - 0.5f;
		float t = Mathf.Min(1f, Mathf.Abs(off) * 2f);
		if (t <= 0.04f)
		{
			return;
		}
		float rate = _step * (0.5f + 7.5f * t);
		float d = ((off > 0f) ? 1f : (-1f)) * rate * Time.deltaTime;
		if (_dragWasZone)
		{
			if (_zoneTarget == null || !ReadZoneValue(_dragAxis, out var cur))
			{
				return;
			}
			WriteZoneValue(_dragAxis, cur + d);
			RefreshZone();
		}
		else
		{
			if (_target == null)
			{
				return;
			}
			if (!ReadData(out var pos, out var rot))
			{
				pos = _target.transform.localPosition;
				rot = _target.transform.localEulerAngles.y;
			}
			if (_dragAxis == 0)
			{
				pos.x += d;
			}
			else if (_dragAxis == 1)
			{
				pos.y += d;
			}
			else if (_dragAxis == 2)
			{
				pos.z += d;
			}
			else
			{
				rot += d;
			}
			WriteBack(pos, rot);
		}
		UpdateFill(_activeSlider, v);
	}

	private void HandleSliderRelease()
	{
		if (_activeSlider == null)
		{
			return;
		}
		bool pressed = false;
		try
		{
			pressed = ((Mouse.current == null) ? Input.GetMouseButton(0) : Mouse.current.leftButton.isPressed);
		}
		catch
		{
			pressed = false;
		}
		if (!pressed)
		{
			Slider s = _activeSlider;
			_activeSlider = null;
			_suppressSlider = true;
			try
			{
				s.value = 0.5f;
			}
			catch
			{
			}
			_suppressSlider = false;
			UpdateFill(s, 0.5f);
		}
	}

	private void SyncOne(Slider s, float cur, bool recenter)
	{
		if (!(s == null) && !(_activeSlider == s) && recenter)
		{
			_suppressSlider = true;
			s.value = 0.5f;
			_suppressSlider = false;
			UpdateFill(s, 0.5f);
		}
	}

	private bool ReadItemValue(int axis, out float v)
	{
		v = 0f;
		if (_target == null)
		{
			return false;
		}
		if (!ReadData(out var pos, out var rot))
		{
			pos = _target.transform.localPosition;
			rot = _target.transform.localEulerAngles.y;
		}
		v = Current(axis, pos, rot);
		return true;
	}

	private void SyncSliders(bool recenter)
	{
		if (_mode == 0)
		{
			for (int i = 0; i < _itemSliders.Length; i++)
			{
				SyncOne(_itemSliders[i], ReadItemValue(i, out var v) ? v : 0f, recenter);
			}
		}
		else
		{
			for (int j = 0; j < _zoneSliders.Length; j++)
			{
				SyncOne(_zoneSliders[j], ReadZoneValue(j, out var v2) ? v2 : 0f, recenter);
			}
		}
	}

	private void SliderSync(int axis, float value, bool zone)
	{
		if (_activeSlider != null)
		{
			return;
		}
		Slider s = null;
		if (zone)
		{
			if (axis >= 0 && axis < _zoneSliders.Length)
			{
				s = _zoneSliders[axis];
			}
		}
		else if (axis >= 0 && axis < _itemSliders.Length)
		{
			s = _itemSliders[axis];
		}
		SyncOne(s, value, recenter: true);
	}

	private void SetShowZone(bool value)
	{
		_showZone = value;
		if (_showZoneButton != null)
		{
			Image img = BtnImage(_showZoneButton);
			if (img != null)
			{
				img.color = (value ? ColAccent : ColButton);
			}
			Text t = _showZoneButton.GetComponentInChildren<Text>();
			if (t != null)
			{
				t.text = (value ? "隐藏范围" : "显示范围");
			}
		}
		UpdateZoneVisual();
	}

	private void UpdateZoneVisual()
	{
		Transform model = null;
		if (_showZone && _mode == 1 && _zoneTarget != null)
		{
			try
			{
				model = _zoneTarget.transform.Find("BaseTransform/Model");
				if (model == null)
				{
					Transform[] all = _zoneTarget.GetComponentsInChildren<Transform>(includeInactive: true);
					if (all != null)
					{
						Transform[] array = all;
						foreach (Transform t in array)
						{
							if (t != null && t.name == "Model")
							{
								model = t;
								break;
							}
						}
					}
				}
			}
			catch
			{
				model = null;
			}
		}
		GameObject go = ((model != null) ? model.gameObject : null);
		if (_zoneVisualGo != null && _zoneVisualGo != go)
		{
			try
			{
				_zoneVisualGo.SetActive(value: false);
			}
			catch
			{
			}
			_zoneVisualGo = null;
		}
		if (!(go != null))
		{
			return;
		}
		try
		{
			if (!go.activeSelf)
			{
				go.SetActive(value: true);
			}
		}
		catch
		{
		}
		_zoneVisualGo = go;
	}

	private void ClosePanel()
	{
		CommitFocusedEdit();
		ClearFieldFocus();
		CloseDropdowns();
		if (_panel != null)
		{
			_panel.SetActive(value: false);
		}
		_suppressSelectFrame = Time.frameCount + 3;
	}

	private bool SelectionSuppressed()
	{
		return Time.frameCount <= _suppressSelectFrame;
	}

	private bool PointerOverPanelControl()
	{
		try
		{
			if (_panel == null || !_panel.activeSelf)
			{
				return false;
			}
			Vector2 sp = PointerPos();
			Il2CppArrayBase<Selectable> list = _panel.GetComponentsInChildren<Selectable>(includeInactive: true);
			int i = 0;
			while (list != null && i < list.Length)
			{
				Selectable s = list[i];
				if (!(s == null) && s.isActiveAndEnabled && s.interactable)
				{
					RectTransform rt = s.transform as RectTransform;
					if (!(rt == null) && RectTransformUtility.RectangleContainsScreenPoint(rt, sp))
					{
						return true;
					}
				}
				i++;
			}
		}
		catch
		{
		}
		return false;
	}

	private bool PointerOverOwnPanel()
	{
		if (_panel == null || !_panel.activeSelf || _panelRt == null)
		{
			return false;
		}
		try
		{
			Vector3 p = PointerPos();
			Vector2 sp = new Vector2(p.x, p.y);
			if (RectTransformUtility.RectangleContainsScreenPoint(_panelRt, sp))
			{
				return true;
			}
			for (int i = 0; i < _dropdowns.Count; i++)
			{
				Dropdown d = _dropdowns[i];
				if (d != null && d.Popup != null && d.Popup.activeSelf && d.PopupRt != null && RectTransformUtility.RectangleContainsScreenPoint(d.PopupRt, sp))
				{
					return true;
				}
			}
		}
		catch
		{
			return false;
		}
		return false;
	}

	private void HandleDrag()
	{
		if (_panel == null || !_panel.activeSelf || _panelRt == null)
		{
			_dragging = false;
			return;
		}
		if (_resizeFlags != 0)
		{
			_dragging = false;
			return;
		}
		bool pressed;
		try
		{
			pressed = Mouse.current != null && Mouse.current.leftButton.isPressed;
		}
		catch
		{
			pressed = false;
		}
		if (!pressed)
		{
			if (_dragging)
			{
				SavePanelPos();
			}
			_dragging = false;
			return;
		}
		Vector3 p = PointerPos();
		if (!_dragging)
		{
			if (ClickPressed() && !PointerOverPanelControl() && _titleRt != null)
			{
				bool inside = false;
				try
				{
					inside = RectTransformUtility.RectangleContainsScreenPoint(_titleRt, new Vector2(p.x, p.y));
				}
				catch
				{
				}
				if (inside)
				{
					_dragging = true;
					_lastPointer = p;
				}
			}
			return;
		}
		Vector3 d = p - _lastPointer;
		_lastPointer = p;
		float s = 1f;
		try
		{
			Canvas c = _panel.GetComponentInParent<Canvas>();
			if (c != null && c.scaleFactor > 0f)
			{
				s = c.scaleFactor;
			}
		}
		catch
		{
		}
		_panelRt.anchoredPosition += new Vector2(d.x / s, d.y / s);
	}

	private void SavePanelPos()
	{
		try
		{
			if (_prefX != null && _prefY != null && _panelRt != null)
			{
				_prefX.Value = _panelRt.anchoredPosition.x;
				_prefY.Value = _panelRt.anchoredPosition.y;
				MelonPreferences.Save();
			}
		}
		catch
		{
		}
	}

	private void HandleResize()
	{
		if (_panel == null || !_panel.activeSelf || _panelRt == null)
		{
			_resizeFlags = 0;
			return;
		}
		bool pressed;
		try
		{
			pressed = Mouse.current != null && Mouse.current.leftButton.isPressed;
		}
		catch
		{
			pressed = false;
		}
		if (!pressed)
		{
			if (_resizeFlags != 0)
			{
				SavePanelSize();
			}
			_resizeFlags = 0;
			return;
		}
		Vector3 p = PointerPos();
		Vector2 sp = new Vector2(p.x, p.y);
		if (_resizeFlags == 0)
		{
			if (ClickPressed())
			{
				int f = HitPanelEdge(sp);
				if (f != 0)
				{
					_resizeFlags = f;
					_resizeStartPointer = sp;
					_resizeStartW = _panelW;
					_resizeStartH = _panelH;
					_resizeStartAnchor = _panelRt.anchoredPosition;
				}
			}
			return;
		}
		float scale = 1f;
		try
		{
			Canvas c = _panel.GetComponentInParent<Canvas>();
			if (c != null && c.scaleFactor > 0f)
			{
				scale = c.scaleFactor;
			}
		}
		catch
		{
		}
		Vector2 d = (sp - _resizeStartPointer) / scale;
		float w = _resizeStartW;
		float h = _resizeStartH;
		Vector2 a = _resizeStartAnchor;
		if (((uint)_resizeFlags & (true ? 1u : 0u)) != 0)
		{
			w = _resizeStartW - d.x;
		}
		if (((uint)_resizeFlags & 2u) != 0)
		{
			w = _resizeStartW + d.x;
			a.x = _resizeStartAnchor.x + d.x;
		}
		if (((uint)_resizeFlags & 4u) != 0)
		{
			h = _resizeStartH - d.y;
		}
		if (((uint)_resizeFlags & 8u) != 0)
		{
			h = _resizeStartH + d.y;
			a.y = _resizeStartAnchor.y + d.y;
		}
		float minW = 420f;
		float minH = ((_mode == 1) ? 396f : 426f);
		if (w < minW)
		{
			if (((uint)_resizeFlags & 2u) != 0)
			{
				a.x = _resizeStartAnchor.x - _resizeStartW + minW;
			}
			w = minW;
		}
		if (h < minH)
		{
			if (((uint)_resizeFlags & 8u) != 0)
			{
				a.y = _resizeStartAnchor.y - _resizeStartH + minH;
			}
			h = minH;
		}
		_panelW = w;
		_panelH = h;
		_modeW[_mode] = w;
		_modeH[_mode] = h;
		ApplyPanelSize();
		_panelRt.anchoredPosition = a;
	}

	private bool PointerOverPopup(Vector2 sp)
	{
		for (int i = 0; i < _dropdowns.Count; i++)
		{
			Dropdown d = _dropdowns[i];
			if (d != null && d.Popup != null && d.Popup.activeSelf && d.PopupRt != null && RectTransformUtility.RectangleContainsScreenPoint(d.PopupRt, sp))
			{
				return true;
			}
		}
		return false;
	}

	private int HitPanelEdge(Vector2 sp)
	{
		if (PointerOverPopup(sp))
		{
			return 0;
		}
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_panelRt, sp, null, out var lp))
		{
			return 0;
		}
		Rect r = _panelRt.rect;
		if (!(lp.x >= r.xMin - 7f) || !(lp.x <= r.xMax + 7f) || !(lp.y >= r.yMin - 7f) || !(lp.y <= r.yMax + 7f))
		{
			return 0;
		}
		int f = 0;
		if (lp.x <= r.xMin + 7f)
		{
			f |= 1;
		}
		if (lp.x >= r.xMax - 7f)
		{
			f |= 2;
		}
		if (lp.y <= r.yMin + 7f)
		{
			f |= 4;
		}
		if (lp.y >= r.yMax - 7f)
		{
			f |= 8;
		}
		return f;
	}

	private void SavePanelSize()
	{
		try
		{
			_modeW[_mode] = _panelW;
			_modeH[_mode] = _panelH;
			if (_mode == 0)
			{
				if (_prefItemW != null)
				{
					_prefItemW.Value = _panelW;
				}
				if (_prefItemH != null)
				{
					_prefItemH.Value = _panelH;
				}
			}
			else
			{
				if (_prefZoneW != null)
				{
					_prefZoneW.Value = _panelW;
				}
				if (_prefZoneH != null)
				{
					_prefZoneH.Value = _panelH;
				}
			}
			if (_panelRt != null)
			{
				if (_prefX != null)
				{
					_prefX.Value = _panelRt.anchoredPosition.x;
				}
				if (_prefY != null)
				{
					_prefY.Value = _panelRt.anchoredPosition.y;
				}
			}
			MelonPreferences.Save();
		}
		catch
		{
		}
	}

	private static Sprite RoundSprite()
	{
		if (_roundSprite != null)
		{
			return _roundSprite;
		}
		try
		{
			Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, mipChain: false);
			tex.wrapMode = TextureWrapMode.Clamp;
			tex.filterMode = FilterMode.Bilinear;
			Color32[] px = new Color32[1024];
			float lo = 12.5f;
			float hi = 19.5f;
			for (int y = 0; y < 32; y++)
			{
				for (int x = 0; x < 32; x++)
				{
					float num = (((float)x < lo) ? (lo - (float)x) : (((float)x > hi) ? ((float)x - hi) : 0f));
					float dy = (((float)y < lo) ? (lo - (float)y) : (((float)y > hi) ? ((float)y - hi) : 0f));
					float d = Mathf.Sqrt(num * num + dy * dy);
					float a = Mathf.Clamp01(12f - d + 0.5f);
					px[y * 32 + x] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(a * 255f));
				}
			}
			tex.SetPixels32(px);
			tex.Apply();
			_roundSprite = Sprite.Create(tex, new Rect(0f, 0f, 32f, 32f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(12f, 12f, 12f, 12f));
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] rounded sprite failed: " + e.Message);
		}
		return _roundSprite;
	}

	private Image MakeRounded(string name, Transform parent, Color col)
	{
		Image image = NewUIObject(name, parent).AddComponent<Image>();
		image.sprite = RoundSprite();
		image.type = Image.Type.Sliced;
		image.color = col;
		return image;
	}

	private void ResetValues()
	{
		CommitFocusedEdit();
		if (!(_target == null))
		{
			WriteBack(_initialPos, _initialRot);
			if (_scaleAvailable)
			{
				CommitScale(_initialScale, preview: false);
			}
		}
	}

	private void ApplyStep(bool zone)
	{
		InputField f = (zone ? _zoneStepInput : _stepInput);
		if (f != null && float.TryParse(f.text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0f)
		{
			_step = v;
			Diag("step = " + v.ToString("0.####"));
		}
	}

	private Font MakeFont()
	{
		try
		{
			Font f = Font.CreateDynamicFontFromOSFont(new string[4] { "Microsoft YaHei", "SimHei", "SimSun", "Arial" }, 15);
			if (f != null)
			{
				return f;
			}
		}
		catch
		{
		}
		try
		{
			return Resources.GetBuiltinResource<Font>("Arial.ttf");
		}
		catch
		{
		}
		return null;
	}

	private static GameObject NewUIObject(string name, Transform parent)
	{
		GameObject go = new GameObject(name);
		go.AddComponent<RectTransform>();
		if (parent != null)
		{
			go.transform.SetParent(parent, worldPositionStays: false);
		}
		return go;
	}

	private static void Place(RectTransform rt, float x, float y, float w, float h)
	{
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rt.anchoredPosition = new Vector2(x, 0f - y);
		rt.sizeDelta = new Vector2(w, h);
	}

	private static void PlaceRight(RectTransform rt, float right, float y, float w, float h)
	{
		rt.anchorMin = new Vector2(1f, 1f);
		rt.anchorMax = new Vector2(1f, 1f);
		rt.pivot = new Vector2(1f, 1f);
		rt.anchoredPosition = new Vector2(0f - right, 0f - y);
		rt.sizeDelta = new Vector2(w, h);
	}

	private static void PlaceStretchTop(RectTransform rt, float left, float right, float y, float h)
	{
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(1f, 1f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.offsetMin = new Vector2(left, 0f - (y + h));
		rt.offsetMax = new Vector2(0f - right, 0f - y);
	}

	private static void PlaceBottomLeft(RectTransform rt, float x, float bottom, float w, float h)
	{
		rt.anchorMin = new Vector2(0f, 0f);
		rt.anchorMax = new Vector2(0f, 0f);
		rt.pivot = new Vector2(0f, 0f);
		rt.anchoredPosition = new Vector2(x, bottom);
		rt.sizeDelta = new Vector2(w, h);
	}

	private static void PlaceBottomRight(RectTransform rt, float right, float bottom, float w, float h)
	{
		rt.anchorMin = new Vector2(1f, 0f);
		rt.anchorMax = new Vector2(1f, 0f);
		rt.pivot = new Vector2(1f, 0f);
		rt.anchoredPosition = new Vector2(0f - right, bottom);
		rt.sizeDelta = new Vector2(w, h);
	}

	private static void PlaceStretchBottom(RectTransform rt, float left, float right, float bottom, float h)
	{
		rt.anchorMin = new Vector2(0f, 0f);
		rt.anchorMax = new Vector2(1f, 0f);
		rt.pivot = new Vector2(0.5f, 0f);
		rt.offsetMin = new Vector2(left, bottom);
		rt.offsetMax = new Vector2(0f - right, bottom + h);
	}

	private static void PlaceFull(RectTransform rt)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
	}

	private Text MakeText(string name, Transform parent, string s, int size, TextAnchor anchor, Color col)
	{
		Text text = NewUIObject(name, parent).AddComponent<Text>();
		text.font = _font;
		text.fontSize = size;
		text.text = s;
		text.alignment = anchor;
		text.color = col;
		text.supportRichText = false;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		text.raycastTarget = false;
		return text;
	}

	private Button MakeButton(string label, Transform parent, Action onClick)
	{
		GameObject go = NewUIObject("Btn", parent);
		Image img = go.AddComponent<Image>();
		img.sprite = RoundSprite();
		img.type = Image.Type.Sliced;
		img.color = ColButton;
		Button b = go.AddComponent<Button>();
		b.targetGraphic = img;
		_buttonImgs[b] = img;
		ColorBlock cb = b.colors;
		cb.normalColor = Color.white;
		cb.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
		cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
		cb.selectedColor = Color.white;
		cb.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.6f);
		cb.fadeDuration = 0.05f;
		b.colors = cb;
		RectTransform obj = (RectTransform)MakeText("T", go.transform, label, 13, TextAnchor.MiddleCenter, Color.white).transform;
		obj.anchorMin = Vector2.zero;
		obj.anchorMax = Vector2.one;
		obj.offsetMin = Vector2.zero;
		obj.offsetMax = Vector2.zero;
		b.onClick.AddListener((Action)delegate
		{
			onClick();
		});
		return b;
	}

	private InputField MakeInput(Transform parent, Action onCommit)
	{
		GameObject go = NewUIObject("Input", parent);
		Image image = go.AddComponent<Image>();
		image.sprite = RoundSprite();
		image.type = Image.Type.Sliced;
		image.color = ColField;
		GameObject gameObject = NewUIObject("Text", go.transform);
		Text t = gameObject.AddComponent<Text>();
		t.font = _font;
		t.fontSize = 13;
		t.color = Color.white;
		t.alignment = TextAnchor.MiddleLeft;
		t.supportRichText = false;
		t.raycastTarget = false;
		RectTransform obj = (RectTransform)gameObject.transform;
		obj.anchorMin = Vector2.zero;
		obj.anchorMax = Vector2.one;
		obj.offsetMin = new Vector2(8f, 3f);
		obj.offsetMax = new Vector2(-8f, -3f);
		InputField inputField = go.AddComponent<InputField>();
		inputField.textComponent = t;
		inputField.contentType = InputField.ContentType.Standard;
		inputField.lineType = InputField.LineType.SingleLine;
		inputField.characterLimit = 16;
		inputField.text = "0";
		inputField.readOnly = true;
		inputField.onEndEdit.AddListener((Action<string>)delegate
		{
			onCommit();
		});
		return inputField;
	}

	private Dropdown MakeDropdown(string name, Transform parent, Action<int> onPick)
	{
		Dropdown d = new Dropdown();
		d.OnPick = onPick;
		GameObject go = NewUIObject(name, parent);
		Image bg = go.AddComponent<Image>();
		bg.sprite = RoundSprite();
		bg.type = Image.Type.Sliced;
		bg.color = ColField;
		Button b = go.AddComponent<Button>();
		b.targetGraphic = bg;
		_buttonImgs[b] = bg;
		ColorBlock cb = b.colors;
		cb.normalColor = Color.white;
		cb.highlightedColor = new Color(1.22f, 1.22f, 1.22f, 1f);
		cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
		cb.selectedColor = Color.white;
		cb.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.6f);
		cb.fadeDuration = 0.05f;
		b.colors = cb;
		d.Label = MakeText("L", go.transform, "-", 12, TextAnchor.MiddleCenter, Color.white);
		RectTransform obj = (RectTransform)d.Label.transform;
		obj.anchorMin = Vector2.zero;
		obj.anchorMax = Vector2.one;
		obj.offsetMin = new Vector2(5f, 1f);
		obj.offsetMax = new Vector2(-5f, -1f);
		b.onClick.AddListener((Action)delegate
		{
			ToggleDropdown(d);
		});
		d.Root = go;
		d.RootRt = (RectTransform)go.transform;
		GameObject popup = NewUIObject(name + "Popup", parent);
		Image image = popup.AddComponent<Image>();
		image.sprite = RoundSprite();
		image.type = Image.Type.Sliced;
		image.color = ColPanel;
		popup.AddComponent<RectMask2D>();
		d.Popup = popup;
		d.PopupRt = (RectTransform)popup.transform;
		RectTransform contentRt = (RectTransform)NewUIObject("Content", popup.transform).transform;
		contentRt.anchorMin = new Vector2(0f, 1f);
		contentRt.anchorMax = new Vector2(0f, 1f);
		contentRt.pivot = new Vector2(0f, 1f);
		contentRt.anchoredPosition = new Vector2(3f, -3f);
		contentRt.sizeDelta = new Vector2(100f, 24f);
		d.Content = contentRt;
		EnsureDropdownRows(d, 4);
		popup.SetActive(value: false);
		_dropdowns.Add(d);
		return d;
	}

	private void EnsureDropdownRows(Dropdown d, int count)
	{
		if (d == null || d.Content == null)
		{
			return;
		}
		while (d.Rows.Count < count)
		{
			int i = d.Rows.Count;
			GameObject row = NewUIObject("Row" + i, d.Content);
			RectTransform rowRt = (RectTransform)row.transform;
			Place(rowRt, 0f, (float)i * 26f, 94f, 24f);
			Image rbg = row.AddComponent<Image>();
			rbg.sprite = RoundSprite();
			rbg.type = Image.Type.Sliced;
			rbg.color = ColButton;
			Button rb = row.AddComponent<Button>();
			rb.targetGraphic = rbg;
			int idx = i;
			rb.onClick.AddListener((Action)delegate
			{
				PickDropdown(d, idx);
			});
			Text rt = MakeText("RT", row.transform, "", 12, TextAnchor.MiddleLeft, Color.white);
			RectTransform obj = (RectTransform)rt.transform;
			obj.anchorMin = Vector2.zero;
			obj.anchorMax = Vector2.one;
			obj.offsetMin = new Vector2(8f, 1f);
			obj.offsetMax = new Vector2(-8f, -1f);
			d.Rows.Add(rb);
			d.RowRts.Add(rowRt);
			d.RowTexts.Add(rt);
			d.RowBgs.Add(rbg);
		}
	}

	private void SetDropdown(Dropdown d, List<string> labels, int selected)
	{
		if (d == null)
		{
			return;
		}
		d.Count = labels.Count;
		EnsureDropdownRows(d, d.Count);
		float rw = ((d.RootRt != null) ? d.RootRt.rect.width : 120f);
		if (rw < 40f)
		{
			rw = 120f;
		}
		for (int i = 0; i < d.Rows.Count; i++)
		{
			bool on = i < d.Count;
			RectTransform rrt = ((i < d.RowRts.Count) ? d.RowRts[i] : null);
			if (rrt != null)
			{
				rrt.sizeDelta = new Vector2(rw - 6f, 24f);
			}
			if (d.Rows[i].gameObject.activeSelf != on)
			{
				d.Rows[i].gameObject.SetActive(on);
			}
			if (on)
			{
				d.RowTexts[i].text = labels[i];
				d.RowBgs[i].color = ((i == selected) ? ColAccent : ColButton);
			}
		}
		float contentH = 6f + (float)Math.Max(1, d.Count) * 26f;
		float popupTop = d.TopY + 32f;
		float viewH = DropdownViewHeight(d);
		d.ContentH = contentH;
		d.ViewH = viewH;
		d.Scroll = 0f;
		if (d.Content != null)
		{
			d.Content.sizeDelta = new Vector2(rw - 6f, contentH - 6f);
			d.Content.anchoredPosition = new Vector2(3f, -3f);
		}
		d.PopupRt.anchorMin = new Vector2(1f, 1f);
		d.PopupRt.anchorMax = new Vector2(1f, 1f);
		d.PopupRt.pivot = new Vector2(1f, 1f);
		d.PopupRt.sizeDelta = new Vector2(rw, viewH);
		d.PopupRt.anchoredPosition = new Vector2(0f - d.Right, 0f - popupTop);
	}

	private void ToggleDropdown(Dropdown d)
	{
		if (d == null || d.Popup == null)
		{
			return;
		}
		bool activeSelf = d.Popup.activeSelf;
		CloseDropdowns();
		if (!activeSelf)
		{
			float popupTop = d.TopY + 32f;
			d.ViewH = DropdownViewHeight(d);
			float rw = ((d.RootRt != null) ? d.RootRt.rect.width : 120f);
			if (rw < 40f)
			{
				rw = 120f;
			}
			d.PopupRt.sizeDelta = new Vector2(rw, d.ViewH);
			d.PopupRt.anchoredPosition = new Vector2(0f - d.Right, 0f - popupTop);
			float maxScroll = Mathf.Max(0f, d.ContentH - d.ViewH);
			d.Scroll = Mathf.Clamp(d.Scroll, 0f, maxScroll);
			if (d.Content != null)
			{
				d.Content.sizeDelta = new Vector2(rw - 6f, d.ContentH - 6f);
				d.Content.anchoredPosition = new Vector2(3f, -3f + d.Scroll);
			}
			d.Popup.transform.SetAsLastSibling();
			d.Popup.SetActive(value: true);
			_openDropdown = d;
		}
	}

	private void PickDropdown(Dropdown d, int index)
	{
		CloseDropdowns();
		Diag("dropdown pick idx=" + index);
		try
		{
			if (d != null && d.OnPick != null)
			{
				d.OnPick(index);
			}
		}
		catch
		{
		}
	}

	private void CloseDropdowns()
	{
		for (int i = 0; i < _dropdowns.Count; i++)
		{
			Dropdown d = _dropdowns[i];
			if (d != null && d.Popup != null && d.Popup.activeSelf)
			{
				d.Popup.SetActive(value: false);
			}
		}
		_openDropdown = null;
	}

	private void HandleDropdownScroll()
	{
		Dropdown d = _openDropdown;
		if (d == null || d.Content == null || d.Popup == null || !d.Popup.activeSelf)
		{
			return;
		}
		UpdateOpenDropdownLayout(d);
		Vector3 p = PointerPos();
		Vector2 sp = new Vector2(p.x, p.y);
		try
		{
			if (!RectTransformUtility.RectangleContainsScreenPoint(d.PopupRt, sp))
			{
				return;
			}
		}
		catch
		{
			return;
		}
		float dy = 0f;
		try
		{
			if (Mouse.current != null)
			{
				dy = Mouse.current.scroll.ReadValue().y;
			}
		}
		catch
		{
		}
		if (Mathf.Abs(dy) < 0.01f)
		{
			try
			{
				dy = Input.mouseScrollDelta.y * 100f;
			}
			catch
			{
			}
		}
		if (!(Mathf.Abs(dy) < 0.01f))
		{
			float max = Mathf.Max(0f, d.ContentH - d.ViewH);
			d.Scroll = Mathf.Clamp(d.Scroll - Mathf.Sign(dy) * 26f, 0f, max);
			d.Content.anchoredPosition = new Vector2(3f, -3f + d.Scroll);
		}
	}

	private void UpdateOpenDropdownLayout(Dropdown d)
	{
		if (d != null && !(d.Popup == null) && !(d.PopupRt == null))
		{
			float popupTop = d.TopY + 32f;
			float available = _panelH - popupTop - 56f;
			d.ViewH = Mathf.Min(d.ContentH, Mathf.Max(26f, available));
			float rw = ((d.RootRt != null) ? d.RootRt.rect.width : 120f);
			if (rw < 40f)
			{
				rw = 120f;
			}
			d.PopupRt.sizeDelta = new Vector2(rw, d.ViewH);
			d.PopupRt.anchoredPosition = new Vector2(0f - d.Right, 0f - popupTop);
			d.Scroll = Mathf.Clamp(d.Scroll, 0f, Mathf.Max(0f, d.ContentH - d.ViewH));
			if (d.Content != null)
			{
				d.Content.sizeDelta = new Vector2(rw - 6f, d.ContentH - 6f);
				d.Content.anchoredPosition = new Vector2(3f, -3f + d.Scroll);
			}
		}
	}

	private float DropdownViewHeight(Dropdown d)
	{
		float popupTop = d.TopY + 32f;
		float available = _panelH - popupTop - 56f;
		return Mathf.Min(d.ContentH, Mathf.Max(26f, available));
	}

	private RoomItemPutType ReadZonePlaceType()
	{
		if (_zoneTarget == null)
		{
			return RoomItemPutType.Floor;
		}
		try
		{
			object v = Prop(_zoneTarget, "PlaceZoneType");
			if (v != null)
			{
				return (RoomItemPutType)Enum.ToObject(typeof(RoomItemPutType), Convert.ToInt32(v));
			}
		}
		catch
		{
		}
		return RoomItemPutType.Floor;
	}

	private unsafe void SetZonePlaceType(RoomItemPutType t)
	{
		if (_zoneTarget == null)
		{
			return;
		}
		try
		{
			IntPtr p = Ptr(_zoneTarget);
			if (p != IntPtr.Zero)
			{
				*(RoomItemPutType*)((byte*)(void*)p + 48) = t;
				Diag("zone placeType -> " + t);
			}
			else
			{
				Diag("zone: null pointer, cannot set placeType");
			}
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] set placeZoneType failed: " + e.Message);
		}
		RefreshZoneDropdowns();
	}

	private void RefreshZoneDropdowns()
	{
		if (_zonePick == null || _zoneTypePick == null)
		{
			return;
		}
		List<string> z = new List<string>();
		int sel = -1;
		for (int j = 0; j < _zones.Count; j++)
		{
			z.Add(j + 1 + "/" + _zones.Count + " " + RoomPlaceZoneIdOf(_zones[j]));
			if (j == _zoneIndex)
			{
				sel = j;
			}
		}
		SetDropdown(_zonePick, z, sel);
		_zonePick.Label.text = ((_zones.Count == 0 || _zoneTarget == null) ? "（无）" : (_zoneIndex + 1 + "/" + _zones.Count + " " + RoomPlaceZoneIdOf(_zoneTarget)));
		List<string> t = new List<string>();
		RoomItemPutType cur = ReadZonePlaceType();
		int tsel = -1;
		for (int i = 0; i < PutTypeFaces.Length; i++)
		{
			t.Add(PutTypeLabel(PutTypeFaces[i]));
			if (PutTypeFaces[i] == cur)
			{
				tsel = i;
			}
		}
		SetDropdown(_zoneTypePick, t, tsel);
		_zoneTypePick.Label.text = PutTypeLabel(cur);
	}

	private void RefreshItemDropdown()
	{
		if (_itemPick == null && _itemPickItem == null)
		{
			return;
		}
		List<string> labels = new List<string>();
		_itemPickList.Clear();
		if (_target == null || _handlerType == null)
		{
			SetDropdown(_itemPick, labels, -1);
			SetDropdown(_itemPickItem, labels, -1);
			if (_itemPick != null)
			{
				_itemPick.Label.text = "-";
			}
			if (_itemPickItem != null)
			{
				_itemPickItem.Label.text = "-";
			}
			return;
		}
		List<Component> items = new List<Component>();
		HashSet<IntPtr> seen = new HashSet<IntPtr>();
		int guard = 0;
		Transform t = _target.transform.parent;
		while (t != null && guard < 64)
		{
			Component h = null;
			try
			{
				h = t.GetComponent(Il2CppType.From(_handlerType));
			}
			catch
			{
			}
			if (h != null)
			{
				Component r2 = Retype(h, _handlerType);
				IntPtr rp2 = Ptr(r2);
				if (rp2 != IntPtr.Zero && seen.Add(rp2))
				{
					items.Insert(0, r2);
				}
			}
			t = t.parent;
			guard++;
		}
		int ancestors = items.Count;
		Component[] desc = null;
		try
		{
			desc = _target.transform.GetComponentsInChildren(Il2CppType.From(_handlerType), includeInactive: true);
		}
		catch
		{
		}
		if (desc != null)
		{
			Component[] array = desc;
			foreach (Component c in array)
			{
				if (!(c == null))
				{
					Component r = Retype(c, _handlerType);
					IntPtr rp = Ptr(r);
					if (!(rp == IntPtr.Zero) && seen.Add(rp))
					{
						items.Add(r);
					}
				}
			}
		}
		int sel = -1;
		for (int i = 0; i < items.Count; i++)
		{
			if (Ptr(items[i]) == Ptr(_target))
			{
				sel = i;
			}
			string nm = ItemName(items[i]);
			if (string.IsNullOrEmpty(nm))
			{
				try
				{
					nm = items[i].gameObject.name;
				}
				catch
				{
					nm = "?";
				}
			}
			int depth = ((i < ancestors) ? i : ancestors);
			labels.Add(Trunc(((depth > 0) ? (new string('.', depth) + " ") : "") + nm, 14));
			_itemPickList.Add(items[i]);
		}
		SetDropdown(_itemPick, labels, sel);
		SetDropdown(_itemPickItem, labels, sel);
		string lab = ((sel >= 0) ? Trunc(ItemName(_target), 12) : "-");
		if (_itemPick != null)
		{
			_itemPick.Label.text = lab;
		}
		if (_itemPickItem != null)
		{
			_itemPickItem.Label.text = lab;
		}
	}

	private void SelectItemByIndex(int i)
	{
		if (i < 0 || i >= _itemPickList.Count)
		{
			return;
		}
		Component h = _itemPickList[i];
		if (h == null)
		{
			return;
		}
		_allowSelectOverPanel = true;
		try
		{
			Select(h);
		}
		finally
		{
			_allowSelectOverPanel = false;
		}
	}

	private void CopyPosition()
	{
		CommitFocusedEdit();
		if (!(_target == null))
		{
			if (!ReadData(out var pos, out var _))
			{
				pos = _target.transform.localPosition;
			}
			_copiedPos = pos;
			_hasCopiedPos = true;
			if (ReadScale(out var sv))
			{
				_copiedScale = sv;
				_hasCopiedScale = true;
			}
			Diag("copied pos " + Fmt(pos));
		}
	}

	private void PastePosition()
	{
		CommitFocusedEdit();
		if (!(_target == null) && _hasCopiedPos)
		{
			if (!ReadData(out var _, out var rot))
			{
				rot = _target.transform.localEulerAngles.y;
			}
			WriteBack(_copiedPos, rot);
			if (_hasCopiedScale && _scaleAvailable)
			{
				CommitScale(_copiedScale, preview: false);
			}
			Diag("pasted pos " + Fmt(_copiedPos));
		}
	}

	private void LogDiagnostics(Component handler, Vector3 pos, float rot)
	{
		try
		{
			Diag("--- select ---");
			Diag("path=" + PathOf(handler.transform));
			Diag("name=" + Fmt(Prop(handler, "RoomItemName")) + "  putType=" + Fmt(Prop(handler, "ItemPutType")));
			Diag("  itemName=" + ItemName(handler) + "  nameGetter=" + (NameGetter() != null));
			Diag("handler=" + handler.GetType().Name + "  placementData=" + ((_targetData == null) ? "null" : _targetData.GetType().Name));
			if (_targetData != null)
			{
				Diag("  PlacedPosition=" + Fmt(Prop(_targetData, "PlacedPosition")) + "  PlacedRotation=" + Fmt(Prop(_targetData, "PlacedRotation")));
				Diag("  VerticalOffset=" + Fmt(Prop(_targetData, "VerticalOffset")) + "  RotationSpeed=" + Fmt(Prop(_targetData, "RotationSpeed")));
				Diag("  zone=" + Fmt(Prop(Prop(_targetData, "RoomPlaceZoneId"), "Id")) + "  itemId=" + Fmt(Prop(Prop(_targetData, "RoomItemId"), "Id")));
			}
			Transform tr = handler.transform;
			Diag("  usedPos=" + Fmt(pos) + "  usedRotY=" + rot);
			Diag("  localPos=" + Fmt(tr.localPosition) + "  worldPos=" + Fmt(tr.position));
			Diag("  localRotY=" + Fmt(tr.localEulerAngles.y) + "  localScale=" + Fmt(tr.localScale));
			Diag("  parent=" + ((tr.parent != null) ? tr.parent.name : "none"));
		}
		catch (Exception e)
		{
			MelonLogger.Warning("[ItemTransformUI] diag error: " + e.Message);
		}
	}

	private static object Prop(object o, string name)
	{
		if (o == null)
		{
			return null;
		}
		try
		{
			PropertyInfo p = o.GetType().GetProperty(name);
			return (p == null) ? null : p.GetValue(o);
		}
		catch
		{
			return null;
		}
	}

	private static string Fmt(object v)
	{
		if (v == null)
		{
			return "null";
		}
		try
		{
			return v.ToString();
		}
		catch
		{
			return "?";
		}
	}

	private static string PathOf(Transform t)
	{
		StringBuilder sb = new StringBuilder();
		int i = 0;
		while (t != null && i < 8)
		{
			sb.Insert(0, "/" + t.name);
			t = t.parent;
			i++;
		}
		return sb.ToString();
	}

	private static Type FindType(string name)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly asm in assemblies)
		{
			Type[] types;
			try
			{
				types = asm.GetTypes();
			}
			catch (ReflectionTypeLoadException ex)
			{
				types = ex.Types;
			}
			catch
			{
				continue;
			}
			Type[] array = types;
			foreach (Type t in array)
			{
				if (t != null && t.Name == name)
				{
					return t;
				}
			}
		}
		return null;
	}
}
