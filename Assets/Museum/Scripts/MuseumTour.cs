using System;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace EdoMuseum
{
    public sealed class MuseumTour : MonoBehaviour
    {
        private const int CollectionSize = 4;
        private const string ResultKey = "EdoMuseum.LastQuiz";
        private static readonly List<XRDisplaySubsystem> Displays = new List<XRDisplaySubsystem>();
        private MuseumGeometry art;
        private MuseumRoom room;
        private Transform rig, view, pointer, panel, preview, hint, dot;
        private TextMesh hintTitle, hintCredit, hintAction;
        private LineRenderer rayLine;
        private TrackedPoseDriver headset;
        private InputAction xrSelect, xrJournal, xrBack, xrTurn, xrTracked;
        private MuseumMarker candidate;
        private float dwell;
        private bool turnHeld, inXR, testing;
        private float yaw, pitch;
        private readonly bool[] collected = new bool[CollectionSize];
        private int found, answer, question, score;

        private void Start()
        {
            art = new MuseumGeometry();
            room = new MuseumRoom(art.Group(transform, "Museum architecture", Vector3.zero), art, this);
            room.Build();
            BuildRig();
            MakeHint();
            if (!Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-museum-smoke") >= 0)
                StartCoroutine(SmokeCheck());
        }

        private void BuildRig()
        {
            rig = art.Group(transform, "XR Origin", MuseumRoom.Arrival);
            rig.gameObject.SetActive(false);
            var offset = art.Group(rig, "Camera Offset", Vector3.zero);
            view = art.Group(offset, "Main Camera", new Vector3(0f, 1.66f, 0f));
            view.gameObject.tag = "MainCamera";
            var camera = view.gameObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.035f;
            camera.farClipPlane = 48f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = MuseumGeometry.Ink;
            view.gameObject.AddComponent<AudioListener>();
            var origin = rig.gameObject.AddComponent<XROrigin>();
            origin.Origin = rig.gameObject;
            origin.Camera = camera;
            origin.CameraFloorOffsetObject = offset.gameObject;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset = 1.66f;
            headset = Track(view, "<XRHMD>", "centerEyePosition", "centerEyeRotation");
            headset.enabled = false;

            const string right = "<XRController>{RightHand}";
            pointer = art.Group(offset, "Right controller", Vector3.zero);
            Track(pointer, right, "pointerPosition", "pointerRotation");
            xrTracked = Action("Controller tracked", right + "/isTracked", InputActionType.Button);
            xrSelect = Action("Select", right + "/triggerPressed", InputActionType.Button);
            xrJournal = Action("Journal", right + "/primaryButton", InputActionType.Button);
            xrBack = Action("Back", right + "/secondaryButton", InputActionType.Button);
            xrTurn = Action("Turn", right + "/primary2DAxis", InputActionType.Value, "Vector2");

            rayLine = pointer.gameObject.AddComponent<LineRenderer>();
            rayLine.sharedMaterial = art.ColorMaterial(MuseumGeometry.Brass, true);
            rayLine.startWidth = 0.008f;
            rayLine.endWidth = 0.002f;
            rayLine.positionCount = 2;
            rayLine.enabled = false;
            dot = art.Primitive(PrimitiveType.Sphere, transform, "Aim dot", Vector3.zero, Vector3.one * 0.025f,
                art.ColorMaterial(MuseumGeometry.Brass, true));
            dot.GetComponent<Collider>().enabled = false;
            dot.gameObject.SetActive(false);
            rig.gameObject.SetActive(true);
        }

        private static TrackedPoseDriver Track(Transform target, string device, string position, string rotation)
        {
            var tracker = target.gameObject.AddComponent<TrackedPoseDriver>();
            tracker.positionInput = new InputActionProperty(new InputAction("Position", InputActionType.Value,
                device + "/" + position, expectedControlType: "Vector3"));
            tracker.rotationInput = new InputActionProperty(new InputAction("Rotation", InputActionType.Value,
                device + "/" + rotation, expectedControlType: "Quaternion"));
            tracker.trackingStateInput = new InputActionProperty(new InputAction("Tracking",
                InputActionType.Value, device + "/trackingState", expectedControlType: "Integer"));
            return tracker;
        }

        private static InputAction Action(string name, string binding, InputActionType type, string control = null)
        {
            var input = new InputAction(name, type, binding, expectedControlType: control);
            input.Enable();
            return input;
        }

        private void OnDestroy()
        {
            xrTracked?.Dispose();
            xrSelect?.Dispose();
            xrJournal?.Dispose();
            xrBack?.Dispose();
            xrTurn?.Dispose();
            art?.Dispose();
            if (Cursor.lockState == CursorLockMode.Locked)
                Cursor.lockState = CursorLockMode.None;
        }

        private void Update()
        {
            if (rig == null)
                return;
            SubsystemManager.GetSubsystems(Displays);
            inXR = Displays.Exists(display => display.running);
            if (headset.enabled != inXR)
            {
                headset.enabled = inXR;
                if (!inXR)
                    view.SetLocalPositionAndRotation(new Vector3(0f, 1.66f, 0f), Quaternion.Euler(pitch, yaw, 0f));
            }
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (inXR)
                UpdateXR();
            else
                UpdateDesktop(keyboard, mouse);

            var gaze = new Ray(view.position, view.forward);
            MuseumMarker gazed = Pick(gaze, out Vector3 gazeEnd);
            bool controller = inXR && xrTracked.IsPressed();
            Ray aim = controller ? new Ray(pointer.position, pointer.forward) : gaze;
            Vector3 end = gazeEnd;
            MuseumMarker aimed = controller ? Pick(aim, out end) : gazed;
            rayLine.enabled = controller;
            if (controller)
            {
                rayLine.SetPosition(0, aim.origin);
                rayLine.SetPosition(1, aimed != null ? end : aim.GetPoint(2.2f));
            }
            dot.gameObject.SetActive(aimed != null);
            if (aimed != null)
                dot.position = end - aim.direction * 0.02f;

            var watched = MatchCandidate(gazed, aimed);
            UpdateHint(watched);
            bool desktopClick = !inXR && (keyboard?.eKey.wasPressedThisFrame == true ||
                (Cursor.lockState == CursorLockMode.Locked && mouse?.leftButton.wasPressedThisFrame == true));
            bool select = desktopClick || (inXR && xrSelect.WasPressedThisFrame());
            if (select)
                (aimed ?? (!controller || panel == null ? gazed : null))?.Activate?.Invoke();
        }

        private MuseumMarker MatchCandidate(MuseumMarker gaze, MuseumMarker aim)
        {
            if (panel == null && gaze != null && gaze.ExhibitIndex >= 0)
                return gaze;
            return aim ?? gaze;
        }

        private void UpdateDesktop(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard == null)
                return;
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (panel != null)
                    ClosePanel();
                else
                    Cursor.lockState = CursorLockMode.None;
            }
            if (keyboard.jKey.wasPressedThisFrame)
                OpenJournal();
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
                Cursor.lockState = CursorLockMode.Locked;
            if (Cursor.lockState == CursorLockMode.Locked && mouse != null)
            {
                Vector2 motion = mouse.delta.ReadValue() * 0.12f;
                yaw += motion.x;
                pitch = Mathf.Clamp(pitch - motion.y, -74f, 74f);
                view.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            if (panel != null)
                return;

            float horizontal = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
            float vertical = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            Vector3 offset = Quaternion.Euler(0f, view.eulerAngles.y, 0f) *
                Vector3.ClampMagnitude(new Vector3(horizontal, 0f, vertical), 1f) * (2.6f * Time.deltaTime);
            Vector3 next = rig.position + offset;
            next.x = Mathf.Clamp(next.x, -5.88f, 5.88f);
            next.z = Mathf.Clamp(next.z, -7.40f, 7.40f);
            if (offset != Vector3.zero && !Physics.CheckSphere(next + Vector3.up * 0.43f, 0.20f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                rig.position = next;
        }

        private void UpdateXR()
        {
            if (xrJournal.WasPressedThisFrame())
                OpenJournal();
            if (xrBack.WasPressedThisFrame())
                ClosePanel();

            float tilt = xrTurn.ReadValue<Vector2>().x;
            if (Mathf.Abs(tilt) < 0.35f)
                turnHeld = false;
            if (Mathf.Abs(tilt) <= 0.75f || turnHeld)
                return;

            turnHeld = true;
            float direction = Mathf.Sign(tilt);
            if (preview != null)
                preview.Rotate(0f, direction * 28f, 0f, Space.Self);
            else if (panel == null)
                rig.RotateAround(view.position, Vector3.up, 30f * direction);
        }

        private MuseumMarker Pick(Ray ray, out Vector3 end)
        {
            end = ray.GetPoint(9f);
            if (!Physics.Raycast(ray, out RaycastHit hit, 9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return null;
            end = hit.point;
            var marker = hit.collider.GetComponent<MuseumMarker>();
            if (marker == null || panel == null || marker.transform.IsChildOf(panel))
                return marker;
            return null;
        }

        internal void Teleport(Vector3 position, float facing)
        {
            ClosePanel();
            if (inXR)
            {
                float angle = Mathf.DeltaAngle(view.eulerAngles.y, facing);
                rig.RotateAround(view.position, Vector3.up, angle);
                Vector3 cameraOffset = view.position - rig.position;
                cameraOffset.y = 0f;
                rig.position = position - cameraOffset;
            }
            else
            {
                rig.position = position;
                rig.rotation = Quaternion.identity;
                yaw = facing;
                pitch = 0f;
                view.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        private void MakeHint()
        {
            hint = art.Group(view, "Gaze card", new Vector3(0f, -0.31f, 1.38f));
            art.Box(hint, "Gaze card", Vector3.zero, new Vector3(0.86f, 0.17f, 0.016f), MuseumGeometry.Ink, unlit: true);
            hintTitle = art.Text(hint, "", new Vector3(0f, 0.045f, -0.013f), 0.042f, MuseumGeometry.Ivory, TextAnchor.MiddleCenter, true);
            hintCredit = art.Text(hint, "", new Vector3(0f, -0.004f, -0.014f), 0.027f, MuseumGeometry.Muted, TextAnchor.MiddleCenter);
            hintAction = art.Text(hint, "", new Vector3(0f, -0.051f, -0.015f), 0.026f, MuseumGeometry.Brass, TextAnchor.MiddleCenter);
            hint.gameObject.SetActive(false);
        }

        private void UpdateHint(MuseumMarker watched)
        {
            if (watched != candidate)
            {
                candidate = watched;
                dwell = 0f;
            }
            dwell += Time.unscaledDeltaTime;
            bool show = watched != null && panel == null && dwell >= 0.32f;
            if (show && !hint.gameObject.activeSelf)
            {
                hintTitle.text = watched.Hint;
                var item = watched.ExhibitIndex >= 0 ? MuseumCatalog.Exhibits[watched.ExhibitIndex] : null;
                hintCredit.text = item?.Credit ?? "";
                hintAction.text = item != null && item.CollectionSlot >= 0
                    ? "Экспонат коллекции · Открыть"
                    : "Нажми спуск / E";
            }
            hint.gameObject.SetActive(show);
        }

        private void MakePanel(string title, string tag)
        {
            ClosePanel();
            Vector3 flat = view.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.001f)
                flat = rig.forward;
            flat.Normalize();
            float distance = 1.47f;
            float width = 1.79f;
            // Looking at the side wall often places the user close to the frame.
            // Keep the card on the visitor's side of the surface.
            if (Physics.Raycast(view.position, flat, out RaycastHit wallHit, distance))
            {
                distance = Mathf.Max(0.52f, wallHit.distance - 0.17f);
                width *= Mathf.Clamp(distance / 1.47f, 0.51f, 1f);
            }
            panel = art.Group(transform, title, view.position + flat * distance + Vector3.down * 0.04f);
            panel.rotation = Quaternion.LookRotation(flat, Vector3.up);
            panel.localScale = Vector3.one * (width / 1.79f);
            art.Box(panel, "Museum card", Vector3.zero, new Vector3(1.79f, 1.18f, 0.042f), MuseumGeometry.Ink, unlit: true);
            art.Box(panel, "Rule", new Vector3(0f, 0.382f, -0.027f), new Vector3(1.65f, 0.009f, 0.01f),
                MuseumGeometry.Brass, unlit: true);
            Label(tag, -0.82f, 0.543f, 0.043f, MuseumGeometry.Brass, true);
            Label(title, -0.82f, 0.472f, 0.085f, MuseumGeometry.Ivory, true);
        }

        private void Label(string value, float x, float y, float size, Color color, bool bold = false)
            => art.Text(panel, value, new Vector3(x, y, -0.050f), size, color, bold: bold);

        private void Button(string label, float x, float y, float width, Action action, bool accent = false)
        {
            var button = art.Group(panel, label, new Vector3(x, y, -0.066f));
            art.Box(button, "Button", Vector3.zero, new Vector3(width, 0.104f, 0.026f),
                accent ? MuseumGeometry.Teal : MuseumGeometry.Hex(0x304047), unlit: true);
            art.Text(button, label, Vector3.back * 0.019f, 0.048f, MuseumGeometry.Ivory, TextAnchor.MiddleCenter, true);
            room.Marker(button, label, action, size: new Vector3(width + 0.01f, 0.108f, 0.05f));
        }

        private void ClosePanel()
        {
            preview = null;
            if (panel == null)
                return;
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
            panel = null;
        }

        internal void OpenExhibit(int index)
        {
            var item = MuseumCatalog.Exhibits[index];
            MakePanel(item.Title, item.Display == MuseumCatalog.Form.Print ? "ГРАВЮРА" : "КЕРАМИКА");
            art.Image(panel, item.Image, new Vector3(-0.47f, 0.015f, -0.043f), new Vector2(0.73f, 0.58f));
            Label(item.Credit, -0.036f, 0.315f, 0.040f, MuseumGeometry.Brass, true);
            Label(Wrap(item.Description, 30), -0.035f, 0.220f, 0.038f, MuseumGeometry.Ivory);
            Label("The Metropolitan Museum of Art", -0.82f, -0.31f, 0.038f, MuseumGeometry.Muted);
            string inspection = item.Display == MuseumCatalog.Form.Print ? "Приблизить" : "Осмотреть 3D";
            Button(inspection, -0.575f, -0.47f, 0.49f, () => OpenInspection(index), true);
            if (item.CollectionSlot >= 0 && !collected[item.CollectionSlot])
                Button("В коллекцию", 0.01f, -0.47f, 0.49f, () => AddToCollection(index), true);
            else if (item.CollectionSlot >= 0)
                Label("В коллекции", -0.20f, -0.425f, 0.047f, MuseumGeometry.Brass, true);
            Button("Закрыть", 0.61f, -0.47f, 0.42f, ClosePanel);
        }

        private void OpenInspection(int index)
        {
            var item = MuseumCatalog.Exhibits[index];
            bool print = item.Display == MuseumCatalog.Form.Print;
            MakePanel(item.Title, print ? "УВЕЛИЧЕННАЯ РЕПРОДУКЦИЯ" : "УЧЕБНАЯ 3D-РЕКОНСТРУКЦИЯ");
            if (print)
            {
                art.Image(panel, item.Image, new Vector3(0f, -0.013f, -0.043f), new Vector2(1.55f, 0.65f));
            }
            else
            {
                art.Image(panel, item.Image, new Vector3(-0.51f, 0.05f, -0.045f), new Vector2(0.59f, 0.48f));
                Label("Фото оригинала", -0.78f, -0.223f, 0.040f, MuseumGeometry.Muted);
                preview = art.Replica(panel, item.Display, new Vector3(0.39f, -0.21f, -0.46f), 0.68f);
                preview.localRotation = Quaternion.Euler(12f, 18f, 0f);
                Button("Влево", 0.18f, -0.324f, 0.28f, () => preview.Rotate(0f, -35f, 0f), true);
                Button("Вправо", 0.56f, -0.324f, 0.31f, () => preview.Rotate(0f, 35f, 0f), true);
            }
            Button("К описанию", -0.57f, -0.47f, 0.52f, () => OpenExhibit(index));
            Button("Закрыть", 0.61f, -0.47f, 0.42f, ClosePanel);
        }

        private void AddToCollection(int index)
        {
            int slot = MuseumCatalog.Exhibits[index].CollectionSlot;
            if (slot < 0 || collected[slot])
                return;
            collected[slot] = true;
            found++;
            OpenJournal();
        }

        internal void OpenJournal()
        {
            MakePanel("Коллекция", "МАРШРУТ · " + found + " ИЗ " + CollectionSize);
            Label("Япония эпохи Эдо · найди золотые метки", -0.82f, 0.305f, 0.055f, MuseumGeometry.Muted);
            foreach (var item in MuseumCatalog.Exhibits)
            {
                int slot = item.CollectionSlot;
                if (slot >= 0)
                {
                    string row = collected[slot] ? item.Title + "  /  " + item.Credit : "Экспонат " + (slot + 1) + " ещё не найден";
                    Label(row, -0.82f, 0.193f - slot * 0.121f, 0.049f,
                        collected[slot] ? MuseumGeometry.Ivory : MuseumGeometry.Muted, collected[slot]);
                }
            }
            if (found == CollectionSize)
                Button("Начать тест", -0.54f, -0.46f, 0.55f, StartQuiz, true);
            else
                Label("Тест откроется после сбора коллекции.", -0.82f, -0.42f, 0.048f, MuseumGeometry.Brass, true);
            Button("В зал", 0.61f, -0.46f, 0.42f, ClosePanel);
        }

        private void StartQuiz()
        {
            question = 0;
            score = 0;
            answer = -1;
            ShowQuestion();
        }

        private void ShowQuestion()
        {
            var item = MuseumCatalog.Questions[question];
            MakePanel("Проверка знаний", "ВОПРОС " + (question + 1) + " ИЗ " + MuseumCatalog.Questions.Length);
            Label(Wrap(item.Prompt, 44), -0.82f, 0.32f, 0.065f, MuseumGeometry.Ivory, true);
            if (answer < 0)
            {
                for (int i = 0; i < item.Answers.Length; i++)
                {
                    int selected = i;
                    Button(item.Answers[i], -0.21f, 0.083f - i * 0.139f, 1.18f, () => Answer(selected), true);
                }
                Button("В зал", 0.61f, -0.47f, 0.42f, ClosePanel);
                return;
            }
            Label(answer == item.Correct ? "Верно!" : "Правильный ответ: " + item.Answers[item.Correct],
                -0.82f, 0.06f, 0.061f, MuseumGeometry.Brass, true);
            Label(Wrap(item.Explanation, 44), -0.82f, -0.090f, 0.058f, MuseumGeometry.Ivory);
            Button(question + 1 == MuseumCatalog.Questions.Length ? "Результат" : "Дальше",
                0.56f, -0.47f, 0.53f, NextQuestion, true);
        }

        private void Answer(int selected)
        {
            if (answer >= 0)
                return;
            answer = selected;
            if (selected == MuseumCatalog.Questions[question].Correct)
                score++;
            ShowQuestion();
        }

        private void NextQuestion()
        {
            answer = -1;
            question++;
            if (question < MuseumCatalog.Questions.Length)
            {
                ShowQuestion();
                return;
            }

            if (!testing)
            {
                PlayerPrefs.SetInt(ResultKey, score);
                PlayerPrefs.Save();
            }
            MakePanel("Экскурсия завершена", "ИТОГ");
            Label("Экспонаты   " + found + " / " + CollectionSize, -0.82f, 0.29f, 0.079f, MuseumGeometry.Ivory, true);
            Label("Верные ответы   " + score + " / " + MuseumCatalog.Questions.Length,
                -0.82f, 0.102f, 0.079f, MuseumGeometry.Ivory, true);
            Label("Результат сохранён на этом устройстве.", -0.82f, -0.142f, 0.053f, MuseumGeometry.Muted);
            Button("Журнал", -0.55f, -0.46f, 0.50f, OpenJournal);
            Button("В зал", 0.61f, -0.46f, 0.42f, ClosePanel, true);
        }

        private static string Wrap(string paragraph, int columns)
        {
            var lines = new List<string>();
            string line = "";
            foreach (string word in paragraph.Split(' '))
            {
                if (line.Length > 0 && line.Length + word.Length + 1 > columns)
                {
                    lines.Add(line);
                    line = "";
                }
                line += (line.Length > 0 ? " " : "") + word;
            }
            lines.Add(line);
            return string.Join("\n", lines);
        }

        private System.Collections.IEnumerator SmokeCheck()
        {
            testing = true;
            yield return new WaitForSecondsRealtime(1f);
            for (int i = 0; i < MuseumCatalog.Exhibits.Length; i++)
            {
                var item = MuseumCatalog.Exhibits[i];
                if (Resources.Load<Texture2D>("Museum/Artwork/" + item.Image) == null)
                {
                    Debug.LogError("MUSEUM CHECK FAILED: missing exhibit image " + item.Image);
                    Application.Quit(2);
                    yield break;
                }
                OpenExhibit(i);
                OpenInspection(i);
                if (panel == null || (item.Display != MuseumCatalog.Form.Print && preview == null))
                {
                    Debug.LogError("MUSEUM CHECK FAILED: inspection " + item.Image);
                    Application.Quit(3);
                    yield break;
                }
                AddToCollection(i);
            }
            if (found != CollectionSize)
            {
                Debug.LogError("MUSEUM CHECK FAILED: collection/inspection");
                Application.Quit(3);
                yield break;
            }
            StartQuiz();
            foreach (var item in MuseumCatalog.Questions)
            {
                Answer(item.Correct);
                NextQuestion();
            }

            Debug.Log("MUSEUM CHECK: " + found + " collected, " + score + " correct; XR=" + inXR +
                "; OpenXR runtime=" + UnityEngine.XR.OpenXR.OpenXRRuntime.name);
            ClosePanel();
            string shot = System.IO.Path.Combine(Application.temporaryCachePath, "edo-museum.png");
            ScreenCapture.CaptureScreenshot(shot);
            yield return new WaitForSecondsRealtime(1.5f);
            Application.Quit(score == MuseumCatalog.Questions.Length ? 0 : 4);
        }
    }
}
