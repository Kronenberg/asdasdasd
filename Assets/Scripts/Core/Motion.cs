using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>Gentle floating around the starting position. Use on visual-only objects.</summary>
    public class Bob : MonoBehaviour
    {
        public Vector2 Amplitude = new Vector2(0f, 6f);
        public float Speed = 1.2f;

        RectTransform rt;
        Vector2 origin;
        float phase;

        void Start()
        {
            rt = (RectTransform)transform;
            origin = rt.anchoredPosition;
            phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            float t = Time.time * Speed + phase;
            rt.anchoredPosition = origin + new Vector2(Mathf.Sin(t * 0.8f) * Amplitude.x, Mathf.Sin(t) * Amplitude.y);
        }
    }

    /// <summary>Slow scale and alpha "breathing", e.g. for glows.</summary>
    public class Breathe : MonoBehaviour
    {
        public float ScaleAmount = 0.06f;
        public float AlphaAmount = 0.25f;
        public float Speed = 1.5f;

        Graphic graphic;
        float baseAlpha, phase;

        void Start()
        {
            graphic = GetComponent<Graphic>();
            if (graphic != null) baseAlpha = graphic.color.a;
            phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            float s = Mathf.Sin(Time.time * Speed + phase);
            transform.localScale = Vector3.one * (1f + s * ScaleAmount);
            if (graphic != null)
            {
                var c = graphic.color;
                c.a = baseAlpha * (1f - AlphaAmount * 0.5f + s * AlphaAmount * 0.5f);
                graphic.color = c;
            }
        }
    }

    /// <summary>Constant rotation.</summary>
    public class Spinner : MonoBehaviour
    {
        public float DegreesPerSecond = 10f;

        void Update() => transform.Rotate(0f, 0f, DegreesPerSecond * Time.deltaTime);
    }

    /// <summary>Juicy button feedback: grows on hover, squishes on press.</summary>
    public class ButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        Selectable selectable;
        bool hovered;

        void Awake() => selectable = GetComponent<Selectable>();

        bool Active => selectable == null || selectable.IsInteractable();

        public void OnPointerEnter(PointerEventData e)
        {
            hovered = true;
            if (!Active) return;
            Tween.ScaleTo(transform, 1.05f, 0.12f);
            Sfx.Hover();
        }

        public void OnPointerExit(PointerEventData e)
        {
            hovered = false;
            if (Active) Tween.ScaleTo(transform, 1f, 0.12f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!Active) return;
            Tween.ScaleTo(transform, 0.94f, 0.08f);
            Sfx.Click();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (Active) Tween.ScaleTo(transform, hovered ? 1.05f : 1f, 0.12f);
        }
    }

    /// <summary>Launches a shooting star every few seconds.</summary>
    public class CometSpawner : MonoBehaviour
    {
        float next;

        void Start() => next = Time.time + Random.Range(1f, 3f);

        void Update()
        {
            if (Time.time < next) return;
            Fx.Comet();
            next = Time.time + Random.Range(2.5f, 6f);
        }
    }
}
