using UnityEngine;
using System.Collections;

public class ShopTrigger : MonoBehaviour
{
    public CanvasGroup shopCanvasGroup;  // reference to the ShopPanel's CanvasGroup
    public float fadeDuration = 0.5f;    // seconds to fade in/out

    private Coroutine currentFade;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // stop any previous fade and start fading in
            if (currentFade != null) StopCoroutine(currentFade);
            currentFade = StartCoroutine(FadeShop(true));
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // stop any previous fade and start fading out
            if (currentFade != null) StopCoroutine(currentFade);
            currentFade = StartCoroutine(FadeShop(false));
        }
    }

    private IEnumerator FadeShop(bool fadeIn)
    {
        float startAlpha = shopCanvasGroup.alpha;
        float endAlpha = fadeIn ? 1 : 0;
        float time = 0f;

        if (!fadeIn)
        {
            shopCanvasGroup.interactable = false;
            shopCanvasGroup.blocksRaycasts = false;
        }

        while (time < fadeDuration)
        {
            time += Time.deltaTime;
            shopCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, time / fadeDuration);
            yield return null;
        }

        shopCanvasGroup.alpha = endAlpha;

        if (fadeIn)
        {
            // Enable UI interaction
            shopCanvasGroup.interactable = true;
            shopCanvasGroup.blocksRaycasts = true;

            // 🧠 SHOW the cursor
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            // Disable UI interaction
            shopCanvasGroup.interactable = false;
            shopCanvasGroup.blocksRaycasts = false;

            // 🧠 HIDE the cursor again
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

}
