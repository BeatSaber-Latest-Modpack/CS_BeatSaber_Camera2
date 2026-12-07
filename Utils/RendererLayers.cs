using HarmonyLib;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Camera2.Utils {
	/*
	 * The games URP renderer filters its draw passes by layer, no matter what a cameras culling mask says.
	 * When we move something onto one of our own layers it has to be drawn by the same passes as the layer
	 * it came from, otherwise it would just vanish for every camera
	 */
	static class RendererLayers {
		static readonly HashSet<(int, int)> mirrored = new HashSet<(int, int)>();

		public static void Mirror(int fromLayer, int toLayer) {
			if(fromLayer == toLayer || !mirrored.Add((fromLayer, toLayer)))
				return;

			if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipelineAsset))
				return;

			var rendererDataList = Traverse.Create(pipelineAsset).Field<ScriptableRendererData[]>("m_RendererDataList").Value;
			if(rendererDataList == null)
				return;

			var fromBit = 1 << fromLayer;
			var toBit = 1 << toLayer;

			int Map(int mask) => (mask & fromBit) != 0 ? mask | toBit : mask;

			foreach(var rendererData in rendererDataList) {
				if(!(rendererData is UniversalRendererData data))
					continue;

				var changed = false;

				void Apply(LayerMask mask, System.Action<LayerMask> set) {
					var mapped = Map(mask);
					if(mapped == mask.value)
						return;

					set(mapped);
					changed = true;
				}

				Apply(data.opaqueLayerMask, x => data.opaqueLayerMask = x);
				Apply(data.transparentLayerMask, x => data.transparentLayerMask = x);
				Apply(data.prepassLayerMask, x => data.prepassLayerMask = x);

				foreach(var feature in data.rendererFeatures) {
					if(feature is RenderObjects renderObjects)
						Apply(renderObjects.settings.filterSettings.LayerMask, x => renderObjects.settings.filterSettings.LayerMask = x);
				}

				// Makes URP rebuild the renderer (And its features passes) with the new masks
				if(changed)
					data.SetDirty();
			}
		}
	}
}
