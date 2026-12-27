// asoyon by y0f (jonathan), https://github.com/y0f/asoyon
// Copyright (c) 2026 y0f (jonathan). This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this file, You can obtain one at https://mozilla.org/MPL/2.0/.
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;

namespace Asoyon
{
    // A remote that lies in the room and that everyone can pick up. The keys press those of the control panel, so the same permissions hold.
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class AsoRemote : UdonSharpBehaviour
    {
        private const float RETURN_SECONDS = 60f;
        // It stays where it is while the last holder is this close.
        private const float NEAR = 5f;
        // Keys that nobody types into the chat.
        private const KeyCode NEXT_KEY = KeyCode.PageDown;
        private const KeyCode PREVIOUS_KEY = KeyCode.PageUp;

        public AsoPlayer player;
        [HideInInspector] public AsoUI panel;
        [HideInInspector] public VRC_Pickup pickup;
        [HideInInspector] public VRCObjectSync sync;

        private bool held;
        private bool listening;
        private int waiting;

        public override void OnPickup()
        {
            held = true;
            VRCPlayerApi local = Networking.LocalPlayer;
            if (listening || !Utilities.IsValid(local) || local.IsUserInVR()) return;
            listening = true;
            _Keys();
        }

        public override void OnPickupUseDown() { _Play(); }

        public override void OnDrop()
        {
            held = false;
            _ReturnLater();
        }

        // Whoever held it may have left the world. The new owner then brings it back.
        public override void OnPlayerLeft(VRCPlayerApi visitor) { if (waiting == 0) _ReturnLater(); }

        public override void OnOwnershipTransferred(VRCPlayerApi owner)
        {
            if (Utilities.IsValid(owner) && owner.isLocal) _ReturnLater();
        }

        private void _ReturnLater()
        {
            waiting++;
            SendCustomEventDelayedSeconds(nameof(_Return), RETURN_SECONDS);
        }

        public void _Return()
        {
            // Only the last of several timers counts.
            waiting--;
            VRCPlayerApi local = Networking.LocalPlayer;
            if (waiting > 0 || !Utilities.IsValid(local) || !local.IsOwner(gameObject) || pickup.IsHeld) return;
            if (Vector3.Distance(local.GetPosition(), transform.position) < NEAR) _ReturnLater();
            else sync.Respawn();
        }

        // Runs every frame, but only on desktop and only while this viewer holds the remote.
        public void _Keys()
        {
            listening = held;
            if (!listening) return;
            if (Input.GetKeyDown(NEXT_KEY)) _Next();
            else if (Input.GetKeyDown(PREVIOUS_KEY)) _Previous();
            SendCustomEventDelayedFrames(nameof(_Keys), 1);
        }

        // The panel also starts the playlist after a stop. A world may have a player without a panel.
        public void _Play()
        {
            if (Utilities.IsValid(panel)) panel._UI_Play();
            else player._PlayPause();
        }

        public void _Next()
        {
            if (Utilities.IsValid(panel)) panel._UI_Next();
            else player._Next();
        }

        public void _Previous()
        {
            if (Utilities.IsValid(panel)) panel._UI_Previous();
            else player._Previous();
        }

        public void _Mute() { player.Audio._ToggleMute(); }
        public void _VolumeDown() { _StepVolume(-0.05f); }
        public void _VolumeUp() { _StepVolume(0.05f); }

        private void _StepVolume(float by)
        {
            AsoAudio audioOut = player.Audio;
            if (audioOut.Muted && by > 0f) audioOut._SetMuted(false);
            audioOut._SetVolume(Mathf.Clamp01(Mathf.Round((audioOut.Volume + by) * 20f) / 20f));
        }
    }
}
