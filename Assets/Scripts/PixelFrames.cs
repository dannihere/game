using UnityEngine;

// 循环播放待机 / 跑动的帧。朝向只翻 X，不旋转身体。
public class PixelFrames : MonoBehaviour
{
    public float fps = 7f;

    SpriteRenderer view;
    Rigidbody2D body;
    Sprite[] idle;
    Sprite[] run;
    int index;
    float timer;
    bool moving;

    void Awake()
    {
        view = GetComponent<SpriteRenderer>();
        body = GetComponentInParent<Rigidbody2D>();
    }

    public void Play(Sprite[] idleFrames, Sprite[] runFrames)
    {
        if (view == null)
            view = GetComponent<SpriteRenderer>();
        idle = idleFrames;
        run = runFrames;
        index = 0;
        timer = 0f;
        if (view != null && idle != null && idle.Length > 0)
            view.sprite = idle[0];
    }

    void Update()
    {
        if (view == null)
            return;
        var isMoving = body != null && body.linearVelocity.sqrMagnitude > 0.05f;
        if (isMoving != moving)
        {
            moving = isMoving;
            index = 0;
            timer = 0f;
        }
        var set = moving && run != null && run.Length > 0 ? run : idle;
        if (set == null || set.Length == 0)
            return;
        timer += Time.deltaTime;
        var step = 1f / Mathf.Max(1f, fps);
        if (timer >= step)
        {
            timer -= step;
            index = (index + 1) % set.Length;
        }
        if (set[index] != null)
            view.sprite = set[index];
    }
}
