using System.Collections;
using Eclipse.Gameplay;
using Eclipse.Gameplay.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Eclipse.Tests
{
    public class PlayerPlayModeTests
    {
        GameObject _ground, _player;

        [SetUp] public void SetUp()
        {
            _ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _ground.transform.localScale = new Vector3(10, 1, 10);
            _player = new GameObject("Player");
            _player.transform.position = new Vector3(0, 0.05f, 0);
            var cc = _player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0);
            _player.AddComponent<PlayerInputReader>();
            _player.AddComponent<PlayerController>();
            _player.AddComponent<PlayerInventory>();
        }

        [TearDown] public void TearDown()
        {
            Object.Destroy(_player);
            Object.Destroy(_ground);
            foreach (var d in Object.FindObjectsByType<Door>()) Object.Destroy(d.gameObject);
        }

        [UnityTest] public IEnumerator Player_MovesForwardAtRunSpeed()
        {
            var input = _player.GetComponent<PlayerInputReader>();
            input.SetOverride(new Vector2(0, 1));
            float start = _player.transform.position.z;
            yield return new WaitForSeconds(1.5f);
            float moved = _player.transform.position.z - start;
            // Klus 3,2 m/s, rozjezd ~0,3 s → zhruba 3,8–4,8 m za 1,5 s
            Assert.That(moved, Is.InRange(3.2f, 5.2f), $"Ujeto {moved:F2} m");
            Assert.That(Mathf.Abs(_player.transform.position.x), Is.LessThan(0.05f));
        }

        [UnityTest] public IEnumerator Player_SprintIsFasterThanRun()
        {
            var input = _player.GetComponent<PlayerInputReader>();
            input.SetOverride(new Vector2(0, 1), sprint: true);
            yield return new WaitForSeconds(1.0f);
            float speed = _player.GetComponent<PlayerController>().CurrentSpeed;
            Assert.That(speed, Is.GreaterThan(MotorSettings.Default.runSpeed));
        }

        [UnityTest] public IEnumerator Player_StaysOnGround_WithGravity()
        {
            _player.transform.position = new Vector3(0, 2f, 0);
            yield return new WaitForSeconds(1.2f);
            Assert.That(_player.transform.position.y, Is.LessThan(0.2f));
            Assert.IsTrue(_player.GetComponent<CharacterController>().isGrounded);
        }

        [UnityTest] public IEnumerator Interact_OpensDoor_AndLockedDoorNeedsKey()
        {
            var interactor = _player.AddComponent<Interactor>();
            interactor.Bind(_player.GetComponent<PlayerInputReader>(), null, _player.GetComponent<PlayerInventory>());

            var hinge = new GameObject("DoorHinge");
            hinge.transform.position = new Vector3(0, 0, 1.2f);
            var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.transform.SetParent(hinge.transform, false);
            leaf.transform.localScale = new Vector3(0.9f, 2f, 0.05f);
            leaf.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            var door = hinge.AddComponent<Door>();
            door.Configure(true, "key_test");
            yield return null;

            var input = _player.GetComponent<PlayerInputReader>();
            input.SetOverride(Vector2.zero, interact: true);
            yield return null; yield return null;
            Assert.IsTrue(door.IsLocked, "Bez klíče musí zůstat zamčeno");
            Assert.IsFalse(door.IsOpen);

            _player.GetComponent<PlayerInventory>().Data.TryAdd("key_test", 1, 0.02f);
            input.SetOverride(Vector2.zero, interact: true);
            yield return null; yield return null;
            Assert.IsFalse(door.IsLocked);
            Assert.IsTrue(door.IsOpen);
            yield return new WaitForSeconds(1f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, hinge.transform.localEulerAngles.y)), Is.GreaterThan(80f));
        }
    }
}
