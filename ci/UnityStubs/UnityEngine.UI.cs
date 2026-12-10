// CI-only compile stubs: UnityEngine.Events, UnityEngine.EventSystems, UnityEngine.UI (uGUI 2.0).
#pragma warning disable 0660, 0661, 0067, 0649, 0169, 0414, 0108, 0114, 1591
using System;
using System.Collections.Generic;

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T0>(T0 arg0);
    public delegate void UnityAction<T0, T1>(T0 arg0, T1 arg1);
    public delegate void UnityAction<T0, T1, T2>(T0 arg0, T1 arg1, T2 arg2);
    public delegate void UnityAction<T0, T1, T2, T3>(T0 arg0, T1 arg1, T2 arg2, T3 arg3);

    public abstract class UnityEventBase
    {
        public int GetPersistentEventCount() => throw null;
        public void RemoveAllListeners() { }
        public void SetPersistentListenerState(int index, UnityEventCallState state) { }
    }
    public enum UnityEventCallState { Off = 0, EditorAndRuntime = 1, RuntimeOnly = 2 }

    [Serializable]
    public class UnityEvent : UnityEventBase
    {
        public UnityEvent() { }
        public void AddListener(UnityAction call) { }
        public void RemoveListener(UnityAction call) { }
        public void Invoke() { }
    }
    [Serializable]
    public class UnityEvent<T0> : UnityEventBase
    {
        public UnityEvent() { }
        public void AddListener(UnityAction<T0> call) { }
        public void RemoveListener(UnityAction<T0> call) { }
        public void Invoke(T0 arg0) { }
    }
    [Serializable]
    public class UnityEvent<T0, T1> : UnityEventBase
    {
        public UnityEvent() { }
        public void AddListener(UnityAction<T0, T1> call) { }
        public void RemoveListener(UnityAction<T0, T1> call) { }
        public void Invoke(T0 arg0, T1 arg1) { }
    }
    [Serializable]
    public class UnityEvent<T0, T1, T2> : UnityEventBase
    {
        public UnityEvent() { }
        public void AddListener(UnityAction<T0, T1, T2> call) { }
        public void RemoveListener(UnityAction<T0, T1, T2> call) { }
        public void Invoke(T0 arg0, T1 arg1, T2 arg2) { }
    }
}

namespace UnityEngine.EventSystems
{
    public abstract class UIBehaviour : MonoBehaviour
    {
        protected virtual void Awake() { }
        protected virtual void OnEnable() { }
        protected virtual void Start() { }
        protected virtual void OnDisable() { }
        protected virtual void OnDestroy() { }
        public virtual bool IsActive() => throw null;
        protected virtual void OnRectTransformDimensionsChange() { }
        protected virtual void OnBeforeTransformParentChanged() { }
        protected virtual void OnTransformParentChanged() { }
        protected virtual void OnDidApplyAnimationProperties() { }
        protected virtual void OnCanvasGroupChanged() { }
        protected virtual void OnCanvasHierarchyChanged() { }
        public bool IsDestroyed() => throw null;
#if UNITY_EDITOR
        protected virtual void OnValidate() { }
        protected virtual void Reset() { }
#endif
    }

    public interface IEventSystemHandler { }
    public interface IPointerEnterHandler : IEventSystemHandler { void OnPointerEnter(PointerEventData eventData); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData eventData); }
    public interface IPointerMoveHandler : IEventSystemHandler { void OnPointerMove(PointerEventData eventData); }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IPointerClickHandler : IEventSystemHandler { void OnPointerClick(PointerEventData eventData); }
    public interface IInitializePotentialDragHandler : IEventSystemHandler { void OnInitializePotentialDrag(PointerEventData eventData); }
    public interface IBeginDragHandler : IEventSystemHandler { void OnBeginDrag(PointerEventData eventData); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData eventData); }
    public interface IEndDragHandler : IEventSystemHandler { void OnEndDrag(PointerEventData eventData); }
    public interface IDropHandler : IEventSystemHandler { void OnDrop(PointerEventData eventData); }
    public interface IScrollHandler : IEventSystemHandler { void OnScroll(PointerEventData eventData); }
    public interface IUpdateSelectedHandler : IEventSystemHandler { void OnUpdateSelected(BaseEventData eventData); }
    public interface ISelectHandler : IEventSystemHandler { void OnSelect(BaseEventData eventData); }
    public interface IDeselectHandler : IEventSystemHandler { void OnDeselect(BaseEventData eventData); }
    public interface IMoveHandler : IEventSystemHandler { void OnMove(AxisEventData eventData); }
    public interface ISubmitHandler : IEventSystemHandler { void OnSubmit(BaseEventData eventData); }
    public interface ICancelHandler : IEventSystemHandler { void OnCancel(BaseEventData eventData); }

    public abstract class AbstractEventData
    {
        public virtual void Reset() { }
        public virtual void Use() { }
        public virtual bool used => throw null;
    }

    public class BaseEventData : AbstractEventData
    {
        public BaseEventData(EventSystem eventSystem) { }
        public BaseInputModule currentInputModule => throw null;
        public GameObject selectedObject { get => throw null; set { } }
    }

    public enum MoveDirection { Left = 0, Up = 1, Right = 2, Down = 3, None = 4 }
    public class AxisEventData : BaseEventData
    {
        public AxisEventData(EventSystem eventSystem) : base(eventSystem) { }
        public Vector2 moveVector { get => throw null; set { } }
        public MoveDirection moveDir { get => throw null; set { } }
    }

    public struct RaycastResult
    {
        public GameObject gameObject { get => throw null; set { } }
        public BaseRaycaster module;
        public float distance;
        public float index;
        public int depth;
        public int sortingLayer;
        public int sortingOrder;
        public Vector3 worldPosition;
        public Vector3 worldNormal;
        public Vector2 screenPosition;
        public int displayIndex;
        public bool isValid => throw null;
        public void Clear() { }
    }

    public class PointerEventData : BaseEventData
    {
        public enum InputButton { Left = 0, Right = 1, Middle = 2 }
        public enum FramePressState { Pressed = 0, Released = 1, PressedAndReleased = 2, NotChanged = 3 }
        public PointerEventData(EventSystem eventSystem) : base(eventSystem) { }
        public GameObject pointerEnter { get => throw null; set { } }
        public GameObject lastPress => throw null;
        public GameObject rawPointerPress { get => throw null; set { } }
        public GameObject pointerDrag { get => throw null; set { } }
        public GameObject pointerClick { get => throw null; set { } }
        public GameObject pointerPress { get => throw null; set { } }
        public RaycastResult pointerCurrentRaycast { get => throw null; set { } }
        public RaycastResult pointerPressRaycast { get => throw null; set { } }
        public List<GameObject> hovered;
        public bool eligibleForClick { get => throw null; set { } }
        public int displayIndex { get => throw null; set { } }
        public int pointerId { get => throw null; set { } }
        public Vector2 position { get => throw null; set { } }
        public Vector2 delta { get => throw null; set { } }
        public Vector2 pressPosition { get => throw null; set { } }
        public float clickTime { get => throw null; set { } }
        public int clickCount { get => throw null; set { } }
        public Vector2 scrollDelta { get => throw null; set { } }
        public bool useDragThreshold { get => throw null; set { } }
        public bool dragging { get => throw null; set { } }
        public InputButton button { get => throw null; set { } }
        public float pressure { get => throw null; set { } }
        public Camera enterEventCamera => throw null;
        public Camera pressEventCamera => throw null;
        public bool IsPointerMoving() => throw null;
        public bool IsScrolling() => throw null;
    }

    public class EventSystem : UIBehaviour
    {
        public static EventSystem current { get => throw null; set { } }
        public bool sendNavigationEvents { get => throw null; set { } }
        public int pixelDragThreshold { get => throw null; set { } }
        public BaseInputModule currentInputModule => throw null;
        public GameObject firstSelectedGameObject { get => throw null; set { } }
        public GameObject currentSelectedGameObject => throw null;
        public bool alreadySelecting => throw null;
        public bool isFocused => throw null;
        public void UpdateModules() { }
        public void SetSelectedGameObject(GameObject selected) { }
        public void SetSelectedGameObject(GameObject selected, BaseEventData pointer) { }
        public void RaycastAll(PointerEventData eventData, List<RaycastResult> raycastResults) { }
        public bool IsPointerOverGameObject() => throw null;
        public bool IsPointerOverGameObject(int pointerId) => throw null;
    }

    public abstract class BaseInputModule : UIBehaviour
    {
        public virtual void Process() { }
        public virtual bool IsModuleSupported() => throw null;
        public virtual bool ShouldActivateModule() => throw null;
        public virtual void DeactivateModule() { }
        public virtual void ActivateModule() { }
        public virtual void UpdateModule() { }
        public virtual bool IsPointerOverGameObject(int pointerId) => throw null;
    }

    public abstract class PointerInputModule : BaseInputModule { }

    public class StandaloneInputModule : PointerInputModule
    {
        public bool forceModuleActive { get => throw null; set { } }
        public float inputActionsPerSecond { get => throw null; set { } }
        public float repeatDelay { get => throw null; set { } }
        public string horizontalAxis { get => throw null; set { } }
        public string verticalAxis { get => throw null; set { } }
        public string submitButton { get => throw null; set { } }
        public string cancelButton { get => throw null; set { } }
    }

    public abstract class BaseRaycaster : UIBehaviour
    {
        public abstract Camera eventCamera { get; }
        public virtual int sortOrderPriority => throw null;
        public virtual int renderOrderPriority => throw null;
        public abstract void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList);
    }

    public class PhysicsRaycaster : BaseRaycaster
    {
        public override Camera eventCamera => throw null;
        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList) { }
    }
}

namespace UnityEngine.UI
{
    using UnityEngine.Events;
    using UnityEngine.EventSystems;

    public enum CanvasUpdate { Prelayout = 0, Layout = 1, PostLayout = 2, PreRender = 3, LatePreRender = 4, MaxUpdateValue = 5 }
    public interface ICanvasElement { void Rebuild(CanvasUpdate executing); Transform transform { get; } void LayoutComplete(); void GraphicUpdateComplete(); bool IsDestroyed(); }
    public interface IClippable { }
    public interface IMaskable { void RecalculateMasking(); }
    public interface IMaterialModifier { Material GetModifiedMaterial(Material baseMaterial); }
    public interface IMeshModifier { void ModifyMesh(VertexHelper verts); }
    public interface ILayoutElement { }
    public interface ILayoutController { }

    public struct UIVertex
    {
        public Vector3 position;
        public Vector3 normal;
        public Vector4 tangent;
        public Color32 color;
        public Vector4 uv0;
        public Vector4 uv1;
        public Vector4 uv2;
        public Vector4 uv3;
        public static UIVertex simpleVert;
    }

    public class VertexHelper : IDisposable
    {
        public VertexHelper() { }
        public VertexHelper(Mesh m) { }
        public int currentVertCount => throw null;
        public int currentIndexCount => throw null;
        public void Clear() { }
        public void Dispose() { }
        public void PopulateUIVertex(ref UIVertex vertex, int i) { }
        public void SetUIVertex(UIVertex vertex, int i) { }
        public void FillMesh(Mesh mesh) { }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0, Vector4 uv1, Vector4 uv2, Vector4 uv3, Vector3 normal, Vector4 tangent) { }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0, Vector4 uv1, Vector3 normal, Vector4 tangent) { }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0) { }
        public void AddVert(UIVertex v) { }
        public void AddTriangle(int idx0, int idx1, int idx2) { }
        public void AddUIVertexQuad(UIVertex[] verts) { }
        public void AddUIVertexStream(List<UIVertex> verts, List<int> indices) { }
        public void AddUIVertexTriangleStream(List<UIVertex> verts) { }
        public void GetUIVertexStream(List<UIVertex> stream) { }
    }

    public abstract class Graphic : UIBehaviour, ICanvasElement
    {
        public static Material defaultGraphicMaterial => throw null;
        protected bool useLegacyMeshGeneration { get => throw null; set { } }
        public virtual Color color { get => throw null; set { } }
        public virtual bool raycastTarget { get => throw null; set { } }
        public Vector4 raycastPadding { get => throw null; set { } }
        public int depth => throw null;
        public RectTransform rectTransform => throw null;
        public Canvas canvas => throw null;
        public CanvasRenderer canvasRenderer => throw null;
        public virtual Material defaultMaterial => throw null;
        public virtual Material material { get => throw null; set { } }
        public virtual Material materialForRendering => throw null;
        public virtual Texture mainTexture => throw null;
        public virtual void SetAllDirty() { }
        public virtual void SetLayoutDirty() { }
        public virtual void SetVerticesDirty() { }
        public virtual void SetMaterialDirty() { }
        public virtual void Rebuild(CanvasUpdate update) { }
        public virtual void LayoutComplete() { }
        public virtual void GraphicUpdateComplete() { }
        protected virtual void UpdateMaterial() { }
        protected virtual void UpdateGeometry() { }
        protected virtual void OnPopulateMesh(VertexHelper vh) { }
        public virtual void OnCullingChanged() { }
        public virtual void SetNativeSize() { }
        public virtual bool Raycast(Vector2 sp, Camera eventCamera) => throw null;
        public Vector2 PixelAdjustPoint(Vector2 point) => throw null;
        public Rect GetPixelAdjustedRect() => throw null;
        public virtual void CrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha) { }
        public virtual void CrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha, bool useRGB) { }
        public virtual void CrossFadeAlpha(float alpha, float duration, bool ignoreTimeScale) { }
        public void RegisterDirtyLayoutCallback(UnityAction action) { }
        public void RegisterDirtyVerticesCallback(UnityAction action) { }
        public void RegisterDirtyMaterialCallback(UnityAction action) { }
        Transform ICanvasElement.transform => throw null;
    }

    public abstract class MaskableGraphic : Graphic, IClippable, IMaskable, IMaterialModifier
    {
        [Serializable] public class CullStateChangedEvent : UnityEvent<bool> { }
        public CullStateChangedEvent onCullStateChanged { get => throw null; set { } }
        public bool maskable { get => throw null; set { } }
        public bool isMaskingGraphic { get => throw null; set { } }
        public virtual Material GetModifiedMaterial(Material baseMaterial) => throw null;
        public virtual void Cull(Rect clipRect, bool validRect) { }
        public virtual void SetClipRect(Rect clipRect, bool validRect) { }
        public virtual void SetClipSoftness(Vector2 clipSoftness) { }
        public virtual void RecalculateClipping() { }
        public virtual void RecalculateMasking() { }
    }

    public class Image : MaskableGraphic, ILayoutElement
    {
        public enum Type { Simple = 0, Sliced = 1, Tiled = 2, Filled = 3 }
        public enum FillMethod { Horizontal = 0, Vertical = 1, Radial90 = 2, Radial180 = 3, Radial360 = 4 }
        public enum OriginHorizontal { Left = 0, Right = 1 }
        public enum OriginVertical { Bottom = 0, Top = 1 }
        public enum Origin90 { BottomLeft = 0, TopLeft = 1, TopRight = 2, BottomRight = 3 }
        public enum Origin180 { Bottom = 0, Left = 1, Top = 2, Right = 3 }
        public enum Origin360 { Bottom = 0, Right = 1, Top = 2, Left = 3 }
        public Sprite sprite { get => throw null; set { } }
        public Sprite overrideSprite { get => throw null; set { } }
        public Type type { get => throw null; set { } }
        public bool preserveAspect { get => throw null; set { } }
        public bool fillCenter { get => throw null; set { } }
        public FillMethod fillMethod { get => throw null; set { } }
        public float fillAmount { get => throw null; set { } }
        public bool fillClockwise { get => throw null; set { } }
        public int fillOrigin { get => throw null; set { } }
        public float alphaHitTestMinimumThreshold { get => throw null; set { } }
        public bool useSpriteMesh { get => throw null; set { } }
        public float pixelsPerUnitMultiplier { get => throw null; set { } }
        public float pixelsPerUnit => throw null;
        public bool hasBorder => throw null;
        public static Material defaultETC1GraphicMaterial => throw null;
        public override Texture mainTexture => throw null;
        public override Material material { get => throw null; set { } }
        public override void SetNativeSize() { }
        public virtual float preferredWidth => throw null;
        public virtual float preferredHeight => throw null;
        public virtual float minWidth => throw null;
        public virtual float minHeight => throw null;
        public virtual float flexibleWidth => throw null;
        public virtual float flexibleHeight => throw null;
        public virtual int layoutPriority => throw null;
        public virtual void CalculateLayoutInputHorizontal() { }
        public virtual void CalculateLayoutInputVertical() { }
    }

    public class RawImage : MaskableGraphic
    {
        public override Texture mainTexture => throw null;
        public Texture texture { get => throw null; set { } }
        public Rect uvRect { get => throw null; set { } }
        public override void SetNativeSize() { }
    }

    public class Text : MaskableGraphic, ILayoutElement
    {
        public Font font { get => throw null; set { } }
        public virtual string text { get => throw null; set { } }
        public bool supportRichText { get => throw null; set { } }
        public bool resizeTextForBestFit { get => throw null; set { } }
        public int resizeTextMinSize { get => throw null; set { } }
        public int resizeTextMaxSize { get => throw null; set { } }
        public TextAnchor alignment { get => throw null; set { } }
        public bool alignByGeometry { get => throw null; set { } }
        public int fontSize { get => throw null; set { } }
        public HorizontalWrapMode horizontalOverflow { get => throw null; set { } }
        public VerticalWrapMode verticalOverflow { get => throw null; set { } }
        public float lineSpacing { get => throw null; set { } }
        public FontStyle fontStyle { get => throw null; set { } }
        public float pixelsPerUnit => throw null;
        public override Texture mainTexture => throw null;
        public virtual float minWidth => throw null;
        public virtual float preferredWidth => throw null;
        public virtual float flexibleWidth => throw null;
        public virtual float minHeight => throw null;
        public virtual float preferredHeight => throw null;
        public virtual float flexibleHeight => throw null;
        public virtual int layoutPriority => throw null;
        public void FontTextureChanged() { }
        public virtual void CalculateLayoutInputHorizontal() { }
        public virtual void CalculateLayoutInputVertical() { }
    }

    public struct ColorBlock : IEquatable<ColorBlock>
    {
        public Color normalColor { get => throw null; set { } }
        public Color highlightedColor { get => throw null; set { } }
        public Color pressedColor { get => throw null; set { } }
        public Color selectedColor { get => throw null; set { } }
        public Color disabledColor { get => throw null; set { } }
        public float colorMultiplier { get => throw null; set { } }
        public float fadeDuration { get => throw null; set { } }
        public static ColorBlock defaultColorBlock;
        public bool Equals(ColorBlock other) => throw null;
    }

    public struct SpriteState : IEquatable<SpriteState>
    {
        public Sprite highlightedSprite { get => throw null; set { } }
        public Sprite pressedSprite { get => throw null; set { } }
        public Sprite selectedSprite { get => throw null; set { } }
        public Sprite disabledSprite { get => throw null; set { } }
        public bool Equals(SpriteState other) => throw null;
    }

    public struct Navigation : IEquatable<Navigation>
    {
        [Flags] public enum Mode { None = 0, Horizontal = 1, Vertical = 2, Automatic = 3, Explicit = 4 }
        public Mode mode { get => throw null; set { } }
        public bool wrapAround { get => throw null; set { } }
        public Selectable selectOnUp { get => throw null; set { } }
        public Selectable selectOnDown { get => throw null; set { } }
        public Selectable selectOnLeft { get => throw null; set { } }
        public Selectable selectOnRight { get => throw null; set { } }
        public static Navigation defaultNavigation => throw null;
        public bool Equals(Navigation other) => throw null;
    }

    public class AnimationTriggers
    {
        public string normalTrigger { get => throw null; set { } }
        public string highlightedTrigger { get => throw null; set { } }
        public string pressedTrigger { get => throw null; set { } }
        public string selectedTrigger { get => throw null; set { } }
        public string disabledTrigger { get => throw null; set { } }
    }

    public class Selectable : UIBehaviour, IMoveHandler, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public enum Transition { None = 0, ColorTint = 1, SpriteSwap = 2, Animation = 3 }
        public static Selectable[] allSelectablesArray => throw null;
        public static int allSelectableCount => throw null;
        public Navigation navigation { get => throw null; set { } }
        public Transition transition { get => throw null; set { } }
        public ColorBlock colors { get => throw null; set { } }
        public SpriteState spriteState { get => throw null; set { } }
        public AnimationTriggers animationTriggers { get => throw null; set { } }
        public Graphic targetGraphic { get => throw null; set { } }
        public bool interactable { get => throw null; set { } }
        public Image image { get => throw null; set { } }
        public Animator animator => throw null;
        public virtual bool IsInteractable() => throw null;
        public virtual Selectable FindSelectable(Vector3 dir) => throw null;
        public virtual Selectable FindSelectableOnLeft() => throw null;
        public virtual Selectable FindSelectableOnRight() => throw null;
        public virtual Selectable FindSelectableOnUp() => throw null;
        public virtual Selectable FindSelectableOnDown() => throw null;
        public virtual void OnMove(AxisEventData eventData) { }
        public virtual void OnPointerDown(PointerEventData eventData) { }
        public virtual void OnPointerUp(PointerEventData eventData) { }
        public virtual void OnPointerEnter(PointerEventData eventData) { }
        public virtual void OnPointerExit(PointerEventData eventData) { }
        public virtual void OnSelect(BaseEventData eventData) { }
        public virtual void OnDeselect(BaseEventData eventData) { }
        public virtual void Select() { }
    }

    public class Button : Selectable, IPointerClickHandler, ISubmitHandler
    {
        [Serializable] public class ButtonClickedEvent : UnityEvent { }
        public ButtonClickedEvent onClick { get => throw null; set { } }
        public virtual void OnPointerClick(PointerEventData eventData) { }
        public virtual void OnSubmit(BaseEventData eventData) { }
    }

    public class Toggle : Selectable, IPointerClickHandler, ISubmitHandler
    {
        public enum ToggleTransition { None = 0, Fade = 1 }
        [Serializable] public class ToggleEvent : UnityEvent<bool> { }
        public ToggleTransition toggleTransition;
        public Graphic graphic;
        public ToggleEvent onValueChanged;
        public ToggleGroup group { get => throw null; set { } }
        public bool isOn { get => throw null; set { } }
        public void SetIsOnWithoutNotify(bool value) { }
        public virtual void OnPointerClick(PointerEventData eventData) { }
        public virtual void OnSubmit(BaseEventData eventData) { }
    }

    public class ToggleGroup : UIBehaviour
    {
        public bool allowSwitchOff { get => throw null; set { } }
        public void SetAllTogglesOff() { }
        public bool AnyTogglesOn() => throw null;
    }

    public class Slider : Selectable, IDragHandler, IInitializePotentialDragHandler
    {
        public enum Direction { LeftToRight = 0, RightToLeft = 1, BottomToTop = 2, TopToBottom = 3 }
        [Serializable] public class SliderEvent : UnityEvent<float> { }
        public RectTransform fillRect { get => throw null; set { } }
        public RectTransform handleRect { get => throw null; set { } }
        public Direction direction { get => throw null; set { } }
        public float minValue { get => throw null; set { } }
        public float maxValue { get => throw null; set { } }
        public bool wholeNumbers { get => throw null; set { } }
        public virtual float value { get => throw null; set { } }
        public float normalizedValue { get => throw null; set { } }
        public SliderEvent onValueChanged { get => throw null; set { } }
        public virtual void SetValueWithoutNotify(float input) { }
        public void SetDirection(Direction direction, bool includeRectLayouts) { }
        public virtual void OnDrag(PointerEventData eventData) { }
        public virtual void OnInitializePotentialDrag(PointerEventData eventData) { }
    }

    public class Scrollbar : Selectable, IBeginDragHandler, IDragHandler, IInitializePotentialDragHandler
    {
        public enum Direction { LeftToRight = 0, RightToLeft = 1, BottomToTop = 2, TopToBottom = 3 }
        [Serializable] public class ScrollEvent : UnityEvent<float> { }
        public RectTransform handleRect { get => throw null; set { } }
        public Direction direction { get => throw null; set { } }
        public float value { get => throw null; set { } }
        public float size { get => throw null; set { } }
        public int numberOfSteps { get => throw null; set { } }
        public ScrollEvent onValueChanged { get => throw null; set { } }
        public virtual void OnBeginDrag(PointerEventData eventData) { }
        public virtual void OnDrag(PointerEventData eventData) { }
        public virtual void OnInitializePotentialDrag(PointerEventData eventData) { }
    }

    public class ScrollRect : UIBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IEndDragHandler, IDragHandler, IScrollHandler
    {
        public enum MovementType { Unrestricted = 0, Elastic = 1, Clamped = 2 }
        public enum ScrollbarVisibility { Permanent = 0, AutoHide = 1, AutoHideAndExpandViewport = 2 }
        [Serializable] public class ScrollRectEvent : UnityEvent<Vector2> { }
        public RectTransform content { get => throw null; set { } }
        public bool horizontal { get => throw null; set { } }
        public bool vertical { get => throw null; set { } }
        public MovementType movementType { get => throw null; set { } }
        public float elasticity { get => throw null; set { } }
        public bool inertia { get => throw null; set { } }
        public float decelerationRate { get => throw null; set { } }
        public float scrollSensitivity { get => throw null; set { } }
        public RectTransform viewport { get => throw null; set { } }
        public Scrollbar horizontalScrollbar { get => throw null; set { } }
        public Scrollbar verticalScrollbar { get => throw null; set { } }
        public ScrollbarVisibility horizontalScrollbarVisibility { get => throw null; set { } }
        public ScrollbarVisibility verticalScrollbarVisibility { get => throw null; set { } }
        public ScrollRectEvent onValueChanged { get => throw null; set { } }
        public Vector2 velocity { get => throw null; set { } }
        public Vector2 normalizedPosition { get => throw null; set { } }
        public float horizontalNormalizedPosition { get => throw null; set { } }
        public float verticalNormalizedPosition { get => throw null; set { } }
        public virtual void StopMovement() { }
        public virtual void OnScroll(PointerEventData data) { }
        public virtual void OnInitializePotentialDrag(PointerEventData eventData) { }
        public virtual void OnBeginDrag(PointerEventData eventData) { }
        public virtual void OnEndDrag(PointerEventData eventData) { }
        public virtual void OnDrag(PointerEventData eventData) { }
        public virtual void Rebuild(CanvasUpdate executing) { }
    }

    public class Mask : UIBehaviour, IMaterialModifier
    {
        public RectTransform rectTransform => throw null;
        public bool showMaskGraphic { get => throw null; set { } }
        public Graphic graphic => throw null;
        public virtual bool MaskEnabled() => throw null;
        public virtual Material GetModifiedMaterial(Material baseMaterial) => throw null;
    }

    public class RectMask2D : UIBehaviour, IClippable
    {
        public Vector4 padding { get => throw null; set { } }
        public Vector2Int softness { get => throw null; set { } }
        public Rect canvasRect => throw null;
        public RectTransform rectTransform => throw null;
        public virtual void PerformClipping() { }
    }

    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize = 0, ScaleWithScreenSize = 1, ConstantPhysicalSize = 2 }
        public enum ScreenMatchMode { MatchWidthOrHeight = 0, Expand = 1, Shrink = 2 }
        public enum Unit { Centimeters = 0, Millimeters = 1, Inches = 2, Points = 3, Picas = 4 }
        public ScaleMode uiScaleMode { get => throw null; set { } }
        public float referencePixelsPerUnit { get => throw null; set { } }
        public float scaleFactor { get => throw null; set { } }
        public Vector2 referenceResolution { get => throw null; set { } }
        public ScreenMatchMode screenMatchMode { get => throw null; set { } }
        public float matchWidthOrHeight { get => throw null; set { } }
        public Unit physicalUnit { get => throw null; set { } }
        public float fallbackScreenDPI { get => throw null; set { } }
        public float defaultSpriteDPI { get => throw null; set { } }
        public float dynamicPixelsPerUnit { get => throw null; set { } }
    }

    public class GraphicRaycaster : BaseRaycaster
    {
        public enum BlockingObjects { None = 0, TwoD = 1, ThreeD = 2, All = 3 }
        public bool ignoreReversedGraphics { get => throw null; set { } }
        public BlockingObjects blockingObjects { get => throw null; set { } }
        public LayerMask blockingMask { get => throw null; set { } }
        public override Camera eventCamera => throw null;
        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList) { }
    }

    public class AspectRatioFitter : UIBehaviour, ILayoutController
    {
        public enum AspectMode { None = 0, WidthControlsHeight = 1, HeightControlsWidth = 2, FitInParent = 3, EnvelopeParent = 4 }
        public AspectMode aspectMode { get => throw null; set { } }
        public float aspectRatio { get => throw null; set { } }
        public virtual void SetLayoutHorizontal() { }
        public virtual void SetLayoutVertical() { }
        public bool IsComponentValidOnObject() => throw null;
        public bool IsAspectModeValid() => throw null;
    }

    public class ContentSizeFitter : UIBehaviour, ILayoutController
    {
        public enum FitMode { Unconstrained = 0, MinSize = 1, PreferredSize = 2 }
        public FitMode horizontalFit { get => throw null; set { } }
        public FitMode verticalFit { get => throw null; set { } }
        public virtual void SetLayoutHorizontal() { }
        public virtual void SetLayoutVertical() { }
    }

    public class LayoutElement : UIBehaviour, ILayoutElement
    {
        public virtual bool ignoreLayout { get => throw null; set { } }
        public virtual float minWidth { get => throw null; set { } }
        public virtual float minHeight { get => throw null; set { } }
        public virtual float preferredWidth { get => throw null; set { } }
        public virtual float preferredHeight { get => throw null; set { } }
        public virtual float flexibleWidth { get => throw null; set { } }
        public virtual float flexibleHeight { get => throw null; set { } }
        public virtual int layoutPriority { get => throw null; set { } }
    }

    public abstract class LayoutGroup : UIBehaviour, ILayoutElement, ILayoutController
    {
        public RectOffset padding { get => throw null; set { } }
        public TextAnchor childAlignment { get => throw null; set { } }
    }

    public abstract class HorizontalOrVerticalLayoutGroup : LayoutGroup
    {
        public float spacing { get => throw null; set { } }
        public bool childForceExpandWidth { get => throw null; set { } }
        public bool childForceExpandHeight { get => throw null; set { } }
        public bool childControlWidth { get => throw null; set { } }
        public bool childControlHeight { get => throw null; set { } }
        public bool childScaleWidth { get => throw null; set { } }
        public bool childScaleHeight { get => throw null; set { } }
        public bool reverseArrangement { get => throw null; set { } }
    }

    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }

    public class GridLayoutGroup : LayoutGroup
    {
        public enum Corner { UpperLeft = 0, UpperRight = 1, LowerLeft = 2, LowerRight = 3 }
        public enum Axis { Horizontal = 0, Vertical = 1 }
        public enum Constraint { Flexible = 0, FixedColumnCount = 1, FixedRowCount = 2 }
        public Corner startCorner { get => throw null; set { } }
        public Axis startAxis { get => throw null; set { } }
        public Vector2 cellSize { get => throw null; set { } }
        public Vector2 spacing { get => throw null; set { } }
        public Constraint constraint { get => throw null; set { } }
        public int constraintCount { get => throw null; set { } }
    }

    public static class LayoutRebuilder
    {
        public static void ForceRebuildLayoutImmediate(RectTransform layoutRoot) { }
        public static void MarkLayoutForRebuild(RectTransform rect) { }
    }

    public abstract class BaseMeshEffect : UIBehaviour, IMeshModifier
    {
        protected Graphic graphic => throw null;
        public abstract void ModifyMesh(VertexHelper vh);
    }

    public class Shadow : BaseMeshEffect
    {
        public Color effectColor { get => throw null; set { } }
        public Vector2 effectDistance { get => throw null; set { } }
        public bool useGraphicAlpha { get => throw null; set { } }
        public override void ModifyMesh(VertexHelper vh) { }
    }

    public class Outline : Shadow
    {
        public override void ModifyMesh(VertexHelper vh) { }
    }

    public class PositionAsUV1 : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper vh) { }
    }

    public class InputField : Selectable
    {
        public enum ContentType { Standard = 0, Autocorrected = 1, IntegerNumber = 2, DecimalNumber = 3, Alphanumeric = 4, Name = 5, EmailAddress = 6, Password = 7, Pin = 8, Custom = 9 }
        [Serializable] public class SubmitEvent : UnityEvent<string> { }
        [Serializable] public class OnChangeEvent : UnityEvent<string> { }
        public string text { get => throw null; set { } }
        public int characterLimit { get => throw null; set { } }
        public ContentType contentType { get => throw null; set { } }
        public Text textComponent { get => throw null; set { } }
        public Graphic placeholder { get => throw null; set { } }
        public SubmitEvent onEndEdit { get => throw null; set { } }
        public OnChangeEvent onValueChanged { get => throw null; set { } }
        public bool isFocused => throw null;
        public void ActivateInputField() { }
        public void DeactivateInputField() { }
    }
}

namespace UnityEngine
{
    [Serializable]
    public class RectOffset
    {
        public RectOffset() { }
        public RectOffset(int left, int right, int top, int bottom) { }
        public int left { get => throw null; set { } }
        public int right { get => throw null; set { } }
        public int top { get => throw null; set { } }
        public int bottom { get => throw null; set { } }
        public int horizontal => throw null;
        public int vertical => throw null;
    }
}
