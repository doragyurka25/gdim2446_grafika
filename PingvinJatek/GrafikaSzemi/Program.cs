    using ImGuiNET;
    using Silk.NET.Maths;
    using Silk.NET.Input;
    using Silk.NET.OpenGL;
    using Silk.NET.OpenGL.Extensions.ImGui;
    using Silk.NET.Windowing;
    using System.Numerics;
    using System.Reflection;

    namespace GrafikaSzemi
    {
        internal class Program
        {
            private static GameModel game;
            private static CameraDescriptor cameraDescriptor;

            private static GlObject penguin, skybox, snow, ice, water,crack, iceCube,snowBall, tree, fish,goldFish,seal, holeRim;

            private static IWindow glWindow;
            private static GL Gl;

            private static float LightIntensity = 1;
            private static float Shininess = 50;
            private static uint program;
            private static IInputContext inputContext;
             private static ImGuiController controller = null;
            static void Main(string[] args)
            {
                WindowOptions options = WindowOptions.Default;
                options.Title = "Pingvin csuszas";
                options.Size = new Vector2D<int>(1024, 768);

                glWindow = Window.Create(options);
                glWindow.Load += GlWindow_Load;
                glWindow.Update += GlWindow_Update;
                glWindow.Render += GlWindow_Render;
                glWindow.Closing += GlWindow_Closing;
                glWindow.Run();
            }

            private static string GetEmbeddedResourceString(string resourceName)
            {
                using var resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("GrafikaSzemi." + resourceName);
                using var reader = new StreamReader(resStream);
                return reader.ReadToEnd();
            }

            private static void GlWindow_Load()
            {
                game = new GameModel();
                cameraDescriptor = new CameraDescriptor();

                Gl = glWindow.CreateOpenGL();
                inputContext = glWindow.CreateInput();
                foreach (var kp in inputContext.Keyboards)
                    kp.KeyDown += Kp_KeyDown;

                controller = new ImGuiController(Gl, glWindow, inputContext);

                penguin = ObjectResourceReader.CreateObjectFromResource(Gl, "penguin.obj", 2.3f, yaw: 90, roll: -16, onGround: true);
                skybox = GlObject.CreateSkyBox(Gl);
                snow = GlObject.CreateSquare(Gl, 0.9f, 0.93f, 0.97f);
                ice = GlObject.CreateSquare(Gl, 0.6f, 0.85f, 1f, 0.4f);
                water = GlObject.CreateSquare(Gl, 0.03f, 0.15f, 0.3f);
                fish = ObjectResourceReader.CreateObjectFromResource(Gl, "fish.obj", 1.3f, yaw: 141.6f, textureName: "fish.png");
                goldFish = ObjectResourceReader.CreateObjectFromResource(Gl, "fish.obj",1.2f, yaw: 141.6f, color: new Vector3D<float>(1f, 0.75f, 0f));
                seal = ObjectResourceReader.CreateObjectFromResource(Gl, "seal.obj", 3.8f);
                tree = ObjectResourceReader.CreateObjectFromResource(Gl, "snow_trees_pack_lowpoly.obj", 3.2f, onGround: true,
                    textureName: "tree.png", objectName: "snowtree_tree1_0", verticalCards: true);
                iceCube = ObjectResourceReader.CreateObjectFromResource(Gl, "ice_cube_texture.obj", 1.7f, onGround: true, textureName: "ice.png");
                snowBall = ObjectResourceReader.CreateObjectFromResource(Gl, "snow_material.obj", 1.7f, onGround: true, textureName: "snowball.png");
                crack = GlObject.CreateDisc(Gl, 0.02f, 0.08f, 0.16f);
                holeRim = GlObject.CreateDisc(Gl, 0.8f, 0.92f, 1f);
                SetUpGlProgramAndShaders();

                Gl.ClearColor(System.Drawing.Color.White);

                glWindow.FramebufferResize += s => Gl.Viewport(s);
            }

            private static uint CompileShader(ShaderType type, string resourceName)
            {
                uint shader = Gl.CreateShader(type);
                Gl.ShaderSource(shader, GetEmbeddedResourceString(resourceName));
                Gl.CompileShader(shader);
                Gl.GetShader(shader, ShaderParameterName.CompileStatus, out int status);
                if (status != (int)GLEnum.True)
                    throw new Exception(resourceName + " failed to compile: " + Gl.GetShaderInfoLog(shader));
                return shader;
            }

            private static void SetUpGlProgramAndShaders()
            {
                uint vshader = CompileShader(ShaderType.VertexShader, "Shaders.VertexShader.vert");
                uint fshader = CompileShader(ShaderType.FragmentShader, "Shaders.FragmentShader.frag");

                program = Gl.CreateProgram();
                Gl.AttachShader(program, vshader);
                Gl.AttachShader(program, fshader);
                Gl.LinkProgram(program);
                Gl.DetachShader(program, vshader);
                Gl.DetachShader(program, fshader);
                Gl.DeleteShader(vshader);
                Gl.DeleteShader(fshader);

                Gl.GetProgram(program, GLEnum.LinkStatus, out var linkStatus);
                if (linkStatus == 0)
                    throw new Exception("Error linking shader " + Gl.GetProgramInfoLog(program));
            }

        private static void Kp_KeyDown(IKeyboard keyboard, Key key, int arg3)
            {
                switch (key)
                {
                    case Key.C:
                        cameraDescriptor.TopView = !cameraDescriptor.TopView;
                        break;
                    case Key.U:
                        cameraDescriptor.ChangePitch(1);
                        break;
                    case Key.J:
                        cameraDescriptor.ChangePitch(-1);
                        break;
                    case Key.I:
                        cameraDescriptor.ChangeDistance(1 / 1.1);
                        break;
                    case Key.K:
                        cameraDescriptor.ChangeDistance(1.1);
                        break;
                    case Key.Space:
                        game.Paused = !game.Paused;
                        break;
                    case Key.R:
                        game = new GameModel();
                        break;
                }
            }
            private static int Axis(Key negative, Key positive)
            {
                var keyboard = inputContext.Keyboards[0];
                return (keyboard.IsKeyPressed(positive) ? 1 : 0) - (keyboard.IsKeyPressed(negative) ? 1 : 0);
            }

            private static void GlWindow_Update(double deltaTime)
            {
                float step = (float)Math.Min(deltaTime, 0.05);
                game.AdvanceTime(step, Axis(Key.Left, Key.Right), Axis(Key.Down, Key.Up));
                cameraDescriptor.Follow(game.Penguin);
                controller.Update((float)deltaTime);
            }

            private static void GlWindow_Render(double deltaTime)
            {
                // ImGui valtoztatja az allapotot ezert minden rendernel meghivom
                Gl.Enable(EnableCap.DepthTest);
                Gl.DepthFunc(DepthFunction.Lequal);
                Gl.Disable(EnableCap.CullFace);
                Gl.Disable(EnableCap.Blend);
                Gl.DepthMask(true);
                Gl.Viewport(glWindow.FramebufferSize);
                Gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
                Gl.UseProgram(program);

                SetViewMatrix();
                SetProjectionMatrix();

                var p = game.Penguin;
                var camera = cameraDescriptor.Position;
                SetUniform3(new Vector3(1, 1, 1) * LightIntensity, "uLightColor");
                SetUniform3(new Vector3(20, 60, p.Z + 20), "uLightPosition");
                SetUniform3(new Vector3(camera.X, camera.Y, camera.Z), "uViewPos");
                Gl.Uniform1(Gl.GetUniformLocation(program, "uShininess"), Shininess);
                Gl.Uniform1(Gl.GetUniformLocation(program, "uPenguinZ"), p.Z);

                foreach (var segment in game.Segments)
                    DrawSegment(segment);

                if (game.Seal != null)
                    Draw(seal, new(1, 1, 1), game.Seal.Position);
                    
                //a pingvin vibral egyet ha utkozik valamivel
                if (game.Invulnerable <= 0 || (int)(game.Invulnerable * 10) % 2 == 0)
                    Draw(penguin, new(1, 1, 1), p, game.PenguinYaw);

                DrawSkybox();
                DrawIce();
                DrawGui();
            }

            private static void DrawSegment(Segment segment)
            {
                const float Length = GameModel.SegmentLength;
                Draw(water, new(60, 1, Length), new(0, -2.5f, segment.CenterZ));
                if (!segment.Ice)
                    Draw(snow, new(60, 1, Length), new(0, 0, segment.CenterZ));
                else
                    // snow banks next to the ice
                    foreach (float side in new[] { -19.5f, 19.5f })
                        Draw(snow, new(21, 1, Length), new(side, 0, segment.CenterZ));

                foreach (var o in segment.Obstacles)
                    Draw(o.IceCube ? iceCube : snowBall, new(1, 1, 1), o.Position, o.Yaw);

                foreach (var t in segment.Trees)
                    Draw(tree, new(t.Scale, t.Scale, t.Scale), t.Position, t.Yaw);

                foreach (var c in segment.Collectibles)
                    Draw(goldFish, new(1, 1, 1), c, (float)game.Time * 2);

                foreach (var f in segment.Fish)
                    Draw(fish, new(1, 1, 1), f.Position, f.Heading);
            }

            private static void DrawIce()
            {
                Gl.Enable(EnableCap.Blend);
                Gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                Gl.DepthMask(false);
                foreach (var segment in game.Segments.Where(s => s.Ice))
                    Draw(ice, new(2 * GameModel.HalfWidth + 2, 1, GameModel.SegmentLength), new(0, 0, segment.CenterZ));
                Gl.DepthMask(true);

                foreach (var c in game.Segments.SelectMany(s => s.Cracks))
                {
                    float size = 2 * GameModel.HoleRadius;
                    Draw(holeRim, new(size + 0.4f, 1, size + 0.4f), c - new Vector3D<float>(0, 0.01f, 0));
                    Draw(crack, new(size, 1, size), c);
                }
            }

            private static void DrawSkybox()
            {
                Gl.Uniform1(Gl.GetUniformLocation(program, "isSkybox"), 1);
                SetModelMatrix(Matrix4X4.CreateTranslation(cameraDescriptor.Position));
                Gl.Uniform1(Gl.GetUniformLocation(program, "uTexture"), 0);
                Gl.ActiveTexture(TextureUnit.Texture0);
                Gl.BindTexture(TextureTarget.Texture2D, skybox.texture.Value);
                skybox.Draw();
                Gl.Uniform1(Gl.GetUniformLocation(program, "isSkybox"), 0);
            }

            private static void Draw(GlObject glObject, Vector3D<float> scale, Vector3D<float> position, float rotationY = 0)
            {
                SetModelMatrix(Matrix4X4.CreateScale(scale.X, scale.Y, scale.Z) * Matrix4X4.CreateRotationY(rotationY) * Matrix4X4.CreateTranslation(position));
                if (glObject.texture.HasValue)
                {
                    Gl.Uniform1(Gl.GetUniformLocation(program, "uUseTexture"), 1);
                    Gl.BindTexture(TextureTarget.Texture2D, glObject.texture.Value);
                }
                glObject.Draw();
                Gl.Uniform1(Gl.GetUniformLocation(program, "uUseTexture"), 0);
            }

            private static int GetLocation(string name)
            {
                int location = Gl.GetUniformLocation(program, name);
                if (location == -1)
                    throw new Exception($"{name} uniform not found on shader.");
                return location;
            }

            private static void SetUniform3(Vector3 value, string name)
            {
                Gl.Uniform3(GetLocation(name), value);
                CheckError();
            }

            private static void DrawGui()
            {
                    ImGui.Begin("Allapot", ImGuiWindowFlags.AlwaysAutoResize);
                    ImGui.Text($"HP: {game.Health}/{GameModel.MaxHealth}");
                    ImGui.Text($"Halak: {game.Score}/{GameModel.WinScore}");
                    ImGui.Text($"Ido: {game.Time:F1} s   Sebesseg: {game.Speed:F0}");
                    if (ImGui.Button(cameraDescriptor.TopView ? "Hatso nezet (C)" : "Felulnezet (C)"))
                        cameraDescriptor.TopView = !cameraDescriptor.TopView;
                    ImGui.SliderFloat("Fenyerosseg", ref LightIntensity, 0, 1);
                    ImGui.SliderFloat("Shininess", ref Shininess, 1, 100);
                    ImGui.Text("Nyilak: iranyitas, Space: szunet, R: ujra");
                    ImGui.Text("U/J: kameraszog, I/K: tavolsag");
                    ImGui.End();

                    if (game.Result != null)
                    {
                        var size = glWindow.Size;
                        ImGui.SetNextWindowPos(new Vector2(size.X / 2f, size.Y / 2f), ImGuiCond.Always, new Vector2(0.5f, 0.5f));
                        ImGui.Begin("Jatek vege", ImGuiWindowFlags.AlwaysAutoResize);
                        bool won = game.Result == "Nyertel!";
                        var color = won ? new Vector4(0.3f, 1f, 0.3f, 1f) : new Vector4(1f, 0.35f, 0.3f, 1f);
                        ImGui.TextColored(color, won ? "SIKER! Gratulalok, nyertel!" : "VESZTETTEL!");
                        ImGui.Text(won ? $"Osszegyujtottel {GameModel.WinScore} halat." : game.Result);
                        ImGui.Text($"Halak: {game.Score}, ido: {game.Time:F1} s");
                        if (ImGui.Button("Uj jatek (R)"))
                            game = new GameModel();
                        ImGui.End();
                    }

                    controller.Render();
            }

            private static unsafe void SetModelMatrix(Matrix4X4<float> modelMatrix)
            {
                Gl.UniformMatrix4(GetLocation("uModel"), 1, false, (float*)&modelMatrix);

                var withoutTranslation = modelMatrix;
                withoutTranslation.M41 = 0;
                withoutTranslation.M42 = 0;
                withoutTranslation.M43 = 0;
                withoutTranslation.M44 = 1;
                Matrix4X4.Invert<float>(withoutTranslation, out var modelInverse);
                var normalMatrix = new Matrix3X3<float>(Matrix4X4.Transpose(modelInverse));

                Gl.UniformMatrix3(GetLocation("uNormal"), 1, false, (float*)&normalMatrix);
                CheckError();
            }

            private static unsafe void SetViewMatrix()
            {
                var viewMatrix = Matrix4X4.CreateLookAt(cameraDescriptor.Position, cameraDescriptor.Target, cameraDescriptor.UpVector);
                Gl.UniformMatrix4(GetLocation("uView"), 1, false, (float*)&viewMatrix);
                CheckError();
            }

            private static unsafe void SetProjectionMatrix()
            {
                var size = glWindow.FramebufferSize;
                var projectionMatrix = Matrix4X4.CreatePerspectiveFieldOfView<float>((float)(Math.PI / 3), size.X / (float)Math.Max(1, size.Y), 0.1f, 200);
                Gl.UniformMatrix4(GetLocation("uProjection"), 1, false, (float*)&projectionMatrix);
                CheckError();
            }

            public static void CheckError()
            {
                var error = (Silk.NET.OpenGL.ErrorCode)Gl.GetError();
                if (error != Silk.NET.OpenGL.ErrorCode.NoError)
                    throw new Exception("GL.GetError() returned " + error);
            }

            private static void GlWindow_Closing()
            {
                foreach (var glObject in new[] { penguin, skybox, snow, ice, water })
                    glObject.Dispose();
            }
        }
    }
