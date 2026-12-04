using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Poker_Card
{
    // 화면에 있는 모든 버튼(Selectable)에 UiSound를 붙인다. 버튼은 씬에도 있고 코드가 그때그때 만들기도 해서,
    // 버튼을 만드는 곳마다 소리를 넣는 대신 Unity가 들고 있는 "켜진 버튼 목록"을 보고 새 버튼에만 붙인다.
    // 게임 시작 때 스스로 하나 만들어지고 씬이 바뀌어도 남는다.
    public class UiSoundAttacher : MonoBehaviour
    {
        // 버튼 수가 같아도 버튼이 바뀌었을 수 있으므로 이 간격마다 한 번은 목록을 훑는다.
        private const float RescanSeconds = 0.5f;

        private readonly HashSet<int> _attached = new HashSet<int>();
        private Selectable[] _buffer = new Selectable[64];
        private int _lastCount = -1;
        private float _timer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            var go = new GameObject("UiSoundAttacher");
            DontDestroyOnLoad(go);
            go.AddComponent<UiSoundAttacher>();
        }

        // 씬이 바뀌면 이전 씬의 버튼은 모두 사라지므로 기억해 둔 목록을 비운다(목록이 계속 커지지 않게).
        private void OnEnable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            _attached.Clear();
            _lastCount = -1;
        }

        private void Update()
        {
            _timer += Time.unscaledDeltaTime;
            int count = Selectable.allSelectableCount;
            if (count == _lastCount && _timer < RescanSeconds)
            {
                return;
            }

            _lastCount = count;
            _timer = 0f;
            if (_buffer.Length < count)
            {
                _buffer = new Selectable[Mathf.NextPowerOfTwo(count)];
            }

            int filled = Selectable.AllSelectablesNoAlloc(_buffer);
            for (int i = 0; i < filled; i++)
            {
                var selectable = _buffer[i];
                if (selectable == null || !_attached.Add(selectable.GetInstanceID()))
                {
                    continue;
                }

                selectable.gameObject.AddComponent<UiSound>();
                if (selectable is Button)
                {
                    selectable.gameObject.AddComponent<UiClickFx>();
                }
            }
        }
    }
}
