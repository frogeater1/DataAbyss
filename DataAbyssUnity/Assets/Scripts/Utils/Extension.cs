using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using FairyGUI;
using UnityEngine;

namespace Utils
{
    public static class Extension
    {
        #region ToUniTask

        public static UniTask TweenFadeAsync(this GObject gObject, float endValue, float duration)
        {
            var task = new UniTaskCompletionSource();
            gObject.TweenFade(endValue, duration).OnComplete(() => task.TrySetResult());
            return task.Task;
        }

        public static UniTask TweenMoveAsync(this GObject gObject, Vector2 endValue, float duration)
        {
            var task = new UniTaskCompletionSource();
            gObject.TweenMove(endValue, duration).OnComplete(() => task.TrySetResult());
            return task.Task;
        }

        public static async UniTask 渐隐(this GObject gObject, float duration = 0.3f)
        {
            gObject.alpha = 1;
            await gObject.TweenFadeAsync(0, duration);
            gObject.alpha = 1;
            gObject.visible = false;
        }

        public static async UniTask 渐显(this GObject gObject, float duration = 0.3f)
        {
            gObject.visible = true;
            gObject.alpha = 0;
            await gObject.TweenFadeAsync(1, duration);
        }

        #endregion

        # region FairyGUI

        public static Vector2 GetCenter(this GObject gObject)
        {
            return new Vector2(gObject.width / 2, gObject.height / 2);
        }


        public static void Shake(this GObject gObject)
        {
            //todo:error音效
            GTween.Shake(gObject.xy, 7f, 0.2f)
                .SetTarget(gObject)
                .OnUpdate(t => gObject.xy = t.value.vec2);
        }

        #endregion
    }
}