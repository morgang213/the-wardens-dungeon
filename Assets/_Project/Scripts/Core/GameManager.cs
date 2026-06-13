using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownRPG.Core
{
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private float restartDelay = 2f;

        private void OnEnable() => GameEvents.PlayerDied += OnPlayerDied;
        private void OnDisable() => GameEvents.PlayerDied -= OnPlayerDied;

        private void OnPlayerDied()
        {
            RunStats.NotifyDeath();
            StartCoroutine(RestartAfterDelay());
        }

        private IEnumerator RestartAfterDelay()
        {
            yield return new WaitForSeconds(restartDelay);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
