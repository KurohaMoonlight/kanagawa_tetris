using KanagawaTetris.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KanagawaTetris.UI
{
    /// <summary>
    /// Plays UI hover and click SFX via KanagawaAudioController when attached to a Selectable/Button.
    /// </summary>
    public class UIButtonSFX : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        private Selectable _selectable;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_selectable != null && !_selectable.IsInteractable())
                return;

            GetAudio()?.PlayUIHover();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_selectable != null && !_selectable.IsInteractable())
                return;

            GetAudio()?.PlayUIClick();
        }

        private static KanagawaAudioController GetAudio()
        {
            return KanagawaAudioController.Instance != null
                ? KanagawaAudioController.Instance
                : FindFirstObjectByType<KanagawaAudioController>();
        }
    }
}
