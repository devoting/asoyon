// asoyon by y0f (jonathan), https://github.com/y0f/asoyon
// Copyright (c) 2026 y0f (jonathan). This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this file, You can obtain one at https://mozilla.org/MPL/2.0/.
using System.IO;
using System.Linq;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.SDKBase;

namespace Asoyon.Editor
{
    // The remote that lies in the room. The one for a hand in VR is in AsoUiBuilder.
    public static class AsoRemoteBuilder
    {
        private const string MeshPath = AsoAssets.Pkg + "/Runtime/Prefabs/Parts/Shared Remote.asset";
        private const string MaterialPath = AsoAssets.Pkg + "/Runtime/Materials/asoyon Remote.mat";
        private const int PickupLayer = 13;
        private const float Unit = 0.0005f;

        private static readonly Vector3 Size = new Vector3(0.06f, 0.018f, 0.19f);
        private static readonly Color32 Shell = new Color32(28, 27, 33, 255), Cell = new Color32(58, 56, 68, 255), Accent = new Color32(236, 106, 160, 255);

        [MenuItem("Tools/asoyon/Dev/Rebuild the shared remote")]
        public static void Build()
        {
            GameObject root = new GameObject("Shared Remote") { layer = PickupLayer };
            root.AddComponent<MeshFilter>().sharedMesh = Body();
            root.AddComponent<MeshRenderer>().sharedMaterial = Skin();
            root.AddComponent<BoxCollider>().size = Size;
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = 0.2f;
            // So that a thin thing does not fall through a table.
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            VRCPickup pickup = root.AddComponent<VRCPickup>();
            pickup.AutoHold = VRC_Pickup.AutoHoldMode.Yes;
            pickup.orientation = VRC_Pickup.PickupOrientation.Any;
            pickup.InteractionText = "Remote";
            pickup.UseText = "Play / pause";
            AsoRemote remote = root.AddUdonSharpComponent<AsoRemote>();
            remote.pickup = pickup;
            remote.sync = root.AddComponent<VRCObjectSync>();
            // Another synced object that bumps into it must not take it over.
            remote.sync.AllowCollisionOwnershipTransfer = false;
            UdonSharpEditorUtility.CopyProxyToUdon(remote);

            // The lower end stays free, because the laser has to reach the pickup there.
            RectTransform face = AsoUiBuilder.Surface(root, "Keys", 120, 268, Unit, new Vector3(-Size.x / 2f, Size.y / 2f + 0.0005f, Size.z / 2f - 0.002f));
            face.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Key(face, remote, "Play", nameof(AsoRemote._Play), "play", 10, 8, 100, 72, Accent);
            Key(face, remote, "Previous", nameof(AsoRemote._Previous), "previous", 10, 88, 46, 52, Cell);
            Key(face, remote, "Next", nameof(AsoRemote._Next), "next", 64, 88, 46, 52, Cell);
            Key(face, remote, "Quieter", nameof(AsoRemote._VolumeDown), "minus", 10, 148, 46, 52, Cell);
            Key(face, remote, "Louder", nameof(AsoRemote._VolumeUp), "plus", 64, 148, 46, 52, Cell);
            Key(face, remote, "Mute", nameof(AsoRemote._Mute), "volume", 10, 208, 100, 52, Cell);
            AsoUiBuilder.Save(root, AsoMenuSetup.RemotePath);
            AssetDatabase.SaveAssets();
        }

        private static void Key(RectTransform face, AsoRemote remote, string name, string method, string icon, float x, float y, float w, float h, Color32 colour)
        {
            Image key = Picture(face, name, x, y, w, h, "round", colour);
            key.raycastTarget = true;
            Image ring = Picture(key.transform, "Ring", 0, 0, w, h, "empty", Color.white);
            Picture(key.transform, "Icon", w / 2 - 14, h / 2 - 14, 28, 28, icon, Color.white).type = Image.Type.Simple;
            Button button = key.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            AsoUiPanel.Swap(button, ring, Sprite("field_ring"), Sprite("ring_pressed"));
            UnityEventTools.AddStringPersistentListener(button.onClick, UdonSharpEditorUtility.GetBackingUdonBehaviour(remote).SendCustomEvent, method);
        }

        private static Image Picture(Transform parent, string name, float x, float y, float w, float h, string sprite, Color colour)
        {
            Image image = AsoUiPanel.Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = Sprite(sprite);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2f;
            image.material = AsoUiAssets.Load<Material>(AsoUiAssets.MaterialPath);
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        private static Sprite Sprite(string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath(AsoUiAssets.SheetPath).OfType<Sprite>().First(sprite => sprite.name == name);
        }

        private static Mesh Body()
        {
            if (!File.Exists(MeshPath))
            {
                AsoDemoMesh shape = new AsoDemoMesh();
                shape.Bevel(Vector3.zero, Size, 0.004f, Color.white);
                Mesh mesh = shape.Make("Shared Remote", AsoDemoSkin.Room);
                // The material has one colour and no pictures.
                mesh.colors32 = null;
                mesh.uv = mesh.uv3 = null;
                AsoDevSkeleton.CreateInPackage(mesh, MeshPath);
            }
            return AsoUiAssets.Load<Mesh>(MeshPath);
        }

        private static Material Skin()
        {
            if (!File.Exists(MaterialPath))
            {
                Material material = new Material(Shader.Find("VRChat/Mobile/Standard Lite")) { color = Shell, enableInstancing = true };
                material.SetFloat("_Metallic", 0f);
                material.SetFloat("_Glossiness", 0.45f);
                AsoDevSkeleton.CreateInPackage(material, MaterialPath);
            }
            return AsoUiAssets.Load<Material>(MaterialPath);
        }
    }
}
