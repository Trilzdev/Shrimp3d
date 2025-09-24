using UnityEngine;

public class SetMaterialsOnEnter : StateMachineBehaviour
{
    // Drag your two materials into this array in the Animator window
    public Material[] materialsToApply;

    // This method runs when an animation state starts playing
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // Find the Skinned Mesh Renderer on the same object as the Animator
        SkinnedMeshRenderer renderer = animator.GetComponent<SkinnedMeshRenderer>();
        
        if (renderer != null && materialsToApply != null && materialsToApply.Length > 0)
        {
            // ⭐ Force the materials to be correct right when the animation starts
            renderer.materials = materialsToApply;
        }
    }
}