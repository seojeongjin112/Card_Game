using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 처음 화면이 열릴 때는 검은 막이 걷히고, 다른 씬으로 갈 때는 카드 휘리릭(UiCardSweep)에 맡긴다. 로비 화면들이 함께 쓴다.
    public class UiScreenFade : MonoBehaviour
    {
        private Image _image;
        private float _seconds;
        private float _clock;
        private string _nextScene;

        public bool IsLeaving => _nextScene != null;

        public static UiScreenFade Create(RectTransform root, float seconds)
        {
            var image = UiBuild.AddImage("Fade", root, Color.black);
            UiBuild.Stretch(image.rectTransform);
            image.raycastTarget = true;
            image.transform.SetAsLastSibling();

            var fade = image.gameObject.AddComponent<UiScreenFade>();
            fade._image = image;
            fade._seconds = seconds;

            // 카드가 걷히며 들어온 화면에는 검은 막을 겹치지 않는다.
            if (UiCardSweep.IsBusy)
            {
                fade._clock = seconds;
                image.color = Color.clear;
            }

            return fade;
        }

        // 이미 떠나는 중이면 무시한다. 떠나는 동안에는 투명한 막이 클릭만 막는다.
        public void GoTo(string sceneName)
        {
            if (IsLeaving)
            {
                return;
            }

            _nextScene = sceneName;
            _image.color = Color.clear;
            _image.raycastTarget = true;
            _image.transform.SetAsLastSibling();
            enabled = false;
            UiCardSweep.Go(sceneName);
        }

        // 다른 창이 막 위로 올라오지 않도록, 새 창을 만든 쪽이 막을 다시 맨 위로 올릴 때 쓴다.
        public void BringToFront()
        {
            _image.transform.SetAsLastSibling();
        }

        private void Update()
        {
            _clock += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_clock / _seconds);
            _image.color = new Color(0f, 0f, 0f, 1f - k);
            if (k >= 1f)
            {
                _image.raycastTarget = false;
                enabled = false;
            }
        }
    }
}
