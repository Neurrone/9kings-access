// Draws every building at each level, back and front pieces together, over gray, into
// out/buildings-live/ for extract.py. Run it in a game with a run loaded:
// curl -X POST --data-binary @render-buildings.cs 127.0.0.1:8774/eval

// The repo is expected at ~/Documents/access-mods/9kings; change this line if yours is elsewhere.
var outDir = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile),
    "Documents/access-mods/9kings/art-descriptions/out/buildings-live/");
System.IO.Directory.CreateDirectory(outDir);
var camGo = new UnityEngine.GameObject("nka_cam");
var cam = camGo.AddComponent<UnityEngine.Camera>();
cam.orthographic = true;
cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
cam.backgroundColor = new UnityEngine.Color(0.5f, 0.5f, 0.5f, 1f);
cam.enabled = false;
var log = new System.Collections.Generic.List<string>();
int saved = 0;
foreach (var build in UnityEngine.Resources.FindObjectsOfTypeAll<Core.Itens.BuildSo>())
{
    if (build.ObjectPrefab == null || build.name.ToLower().StartsWith("z")) continue;
    int backs = build.BuildSprites != null ? build.BuildSprites.Length : 0;
    int fronts = build.FrontBuildSprites != null ? build.FrontBuildSprites.Length : 0;
    int levels = System.Math.Max(System.Math.Max(backs, fronts), 1);
    for (int lv = 0; lv < levels; lv++)
    {
        var go = UnityEngine.Object.Instantiate(build.ObjectPrefab);
        go.transform.position = new UnityEngine.Vector3(5000, 5000, 0);
        foreach (var mb in go.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true)) mb.enabled = false;
        foreach (var ps in go.GetComponentsInChildren<UnityEngine.ParticleSystem>(true)) ps.gameObject.SetActive(false);
        var srs = new System.Collections.Generic.List<UnityEngine.SpriteRenderer>(go.GetComponentsInChildren<UnityEngine.SpriteRenderer>(true));
        if (srs.Count == 0) { UnityEngine.Object.DestroyImmediate(go); log.Add(build.name + ": no renderers"); break; }
        UnityEngine.Sprite back = backs > 0 ? build.BuildSprites[System.Math.Min(lv, backs - 1)] : null;
        UnityEngine.Sprite front = fronts > 0 ? build.FrontBuildSprites[System.Math.Min(lv, fronts - 1)] : null;
        if (build is Core.Itens.CastleSo && backs == 0) { if (srs.Count > 1) srs[1].sprite = front; }
        else { srs[0].sprite = back; srs[0].gameObject.SetActive(true); if (srs.Count > 1) srs[1].sprite = front; }
        if (srs.Count > 1 && front != null) srs[1].gameObject.SetActive(true);
        bool any = false;
        var bounds = new UnityEngine.Bounds();
        foreach (var sr in srs)
        {
            if (sr.sprite == null || !sr.gameObject.activeInHierarchy) continue;
            sr.enabled = true;
            if (!any) { bounds = sr.bounds; any = true; } else bounds.Encapsulate(sr.bounds);
        }
        if (!any) { UnityEngine.Object.DestroyImmediate(go); log.Add(build.name + " " + (lv + 1) + ": nothing to draw"); continue; }
        float h = bounds.size.y * 0.55f, w = bounds.size.x * 0.55f;
        int pxH = 800, pxW = System.Math.Max(64, (int)(800 * (w / h)));
        if (pxW > 1200) { pxW = 1200; pxH = System.Math.Max(64, (int)(1200 * (h / w))); }
        cam.orthographicSize = h;
        cam.aspect = (float)pxW / pxH;
        cam.transform.position = new UnityEngine.Vector3(bounds.center.x, bounds.center.y, bounds.center.z - 50);
        var rt = new UnityEngine.RenderTexture(pxW, pxH, 24, UnityEngine.RenderTextureFormat.ARGB32);
        rt.filterMode = UnityEngine.FilterMode.Point;
        cam.targetTexture = rt;
        cam.Render();
        UnityEngine.RenderTexture.active = rt;
        var tex = new UnityEngine.Texture2D(pxW, pxH, UnityEngine.TextureFormat.RGBA32, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, pxW, pxH), 0, 0);
        tex.Apply();
        UnityEngine.RenderTexture.active = null;
        cam.targetTexture = null;
        System.IO.File.WriteAllBytes(outDir + build.name + " " + (lv + 1) + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex));
        saved++;
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(go);
    }
}
UnityEngine.Object.DestroyImmediate(camGo);
"saved " + saved + "; " + string.Join("; ", log)
