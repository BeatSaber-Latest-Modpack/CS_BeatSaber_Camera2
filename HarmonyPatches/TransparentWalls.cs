using Camera2.Utils;
using HarmonyLib;
using UnityEngine;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(StretchableObstacle), nameof(StretchableObstacle.SetAllProperties))]
	static class TransparentWalls {
		// Only for our own layers, which the games renderer knows nothing about
		static void MoveToLayer(GameObject gameObject, VisibilityLayers layer) {
			RendererLayers.Mirror(gameObject.layer, (int)layer);
			gameObject.layer = (int)layer;
		}

		static void Postfix(Transform ____obstacleCore, ParametricBoxFakeGlowController ____obstacleFakeGlow, MaterialPropertyBlockController[] ____materialPropertyBlockControllers) {
			if(____obstacleCore != null) {
				// No-Bloom inner wall texture thingy
				if(____obstacleFakeGlow != null && ____obstacleFakeGlow.enabled == true) {
					____obstacleFakeGlow.gameObject.layer = (int)VisibilityLayers.Walls;

					// This is PROBABLY not perfect, we'll have to see if this breaks at some point
					if(____materialPropertyBlockControllers.Length > 1)
						MoveToLayer(____materialPropertyBlockControllers[1].gameObject, VisibilityLayers.WallTextures);
				}

				/*
				 * With Screen Displacement Effects on and wall quality High, the game puts the wall core on its
				 * ScreenDisplacement layer. Only the games ScreenDisplacementEffectRendererFeature draws that layer,
				 * after it grabbed the screen. Moved to our layer, the core got drawn in the normal transparent pass
				 * instead, before any grab exists for our cameras, and came out black. So it stays on that layer and
				 * our cameras show or hide it through the layer itself (See CameraSettings.ApplyLayerBitmask)
				 */
				if(____obstacleCore.gameObject.layer != VisibilityLayersUtil.ScreenDisplacement)
					MoveToLayer(____obstacleCore.gameObject, VisibilityLayers.WallTextures);
			}

			//____obstacleFakeGlow.enabled = false;
		}

		public static void MakeWallsOpaqueForMainCam() {
			var a = Camera.main;
			if(a != null) {
#if DEBUG
				Plugin.Log.Info("Made walls opaque for main cam!");
#endif
				a.cullingMask |= (int)VisibilityMasks.WallTextures;
			}
		}
	}
}
