using System.Collections;
using UnityEngine;

public class ExplosionPulse : MonoBehaviour
{
    public float growDuration = 0.25f;
    public float shrinkDuration = 0.35f;
    public Vector3 maxScale = new Vector3(3f, 3f, 3f);

    void Start()
    {
        StartCoroutine(AnimateExplosion());
    }

    private IEnumerator AnimateExplosion()
    {
        Vector3 initialScale = Vector3.zero;
        transform.localScale = initialScale;

        float t = 0f;
        while (t < growDuration)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(initialScale, maxScale, t / growDuration);
            yield return null;
        }

        t = 0f;
        while (t < shrinkDuration)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(maxScale, Vector3.zero, t / shrinkDuration);
            yield return null;
        }

        Destroy(gameObject);
    }
}