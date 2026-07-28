using UnityEngine;
using UnityEngine.Rendering;

namespace MiPrefabsPainter.Painting
{
    // Hidden/Internal-Colored is the immediate mode material the editor itself draws
    // handles with. Set up here to blend and to leave the depth buffer alone, so
    // nothing drawn with it occludes the scene it is being drawn over.
    //
    // Two things use it and they want different culling, so it is made per caller
    // rather than shared: a ghost is a solid prefab and only its front faces should
    // show, a patch draped over the ground has to be visible from underneath too.
    public static class ImmediateMaterial
    {

        public static Material Create(CullMode cull, CompareFunction zTest = CompareFunction.LessEqual)
        {
            Material material = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };

            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_Cull", (int)cull);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_ZTest", (int)zTest);

            return material;
        }
    }
}
