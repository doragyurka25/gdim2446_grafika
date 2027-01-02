using Silk.NET.OpenGL;
using StbImageSharp;

namespace GrafikaSzemi
{
    internal class GlObject : IDisposable
    {
        uint vao;

        uint vertices;

        uint colors;

        public uint? texture;

        uint indices;

        uint indexArrayLength;

        GL Gl;

        private bool disposedValue;


        public static GlObject CreateSquare(GL Gl, float r, float g, float b, float a = 1)
        {
            float[] vertexArray = [
                -0.5f, 0f, 0.5f, 0f, 1f, 0f,
                0.5f, 0f, 0.5f, 0f, 1f, 0f,
                0.5f, 0f, -0.5f, 0f, 1f, 0f,
                -0.5f, 0f, -0.5f, 0f, 1f, 0f];
            float[] colorArray = [r, g, b, a, r, g, b, a, r, g, b, a, r, g, b, a];
            return CreateGlObjectFromDescriptions(Gl, vertexArray, colorArray, [0, 1, 2, 0, 2, 3]);
        }

        public static unsafe GlObject CreateSkyBox(GL Gl)
        {
            // vx, vy, vz, nx, ny, nz, tu, tv
            float[] vertexArray = new float[] {
                // felso fele
                -0.5f, 0.5f, 0.5f, 0f, -1f, 0f, 1f/4f, 0f/4f,
                0.5f, 0.5f, 0.5f, 0f, -1f, 0f, 2f/4f, 0f/4f,
                0.5f, 0.5f, -0.5f, 0f, -1f, 0f, 2f/4f, 1f/3f,
                -0.5f, 0.5f, -0.5f, 0f, -1f, 0f, 1f/4f, 1f/3f,

                // elso fele
                -0.5f, 0.5f, 0.5f, 0f, 0f, -1f, 1, 1f/3f,
                -0.5f, -0.5f, 0.5f, 0f, 0f, -1f, 4f/4f, 2f/3f,
                0.5f, -0.5f, 0.5f, 0f, 0f, -1f, 3f/4f, 2f/3f,
                0.5f, 0.5f, 0.5f, 0f, 0f, -1f,  3f/4f, 1f/3f,

                // bal fele
                -0.5f, 0.5f, 0.5f, 1f, 0f, 0f, 0, 1f/3f,
                -0.5f, 0.5f, -0.5f, 1f, 0f, 0f,1f/4f, 1f/3f,
                -0.5f, -0.5f, -0.5f, 1f, 0f, 0f, 1f/4f, 2f/3f,
                -0.5f, -0.5f, 0.5f, 1f, 0f, 0f, 0f/4f, 2f/3f,

                // also fele
                -0.5f, -0.5f, 0.5f, 0f, 1f, 0f, 1f/4f, 1f,
                0.5f, -0.5f, 0.5f,0f, 1f, 0f, 2f/4f, 1f,
                0.5f, -0.5f, -0.5f,0f, 1f, 0f, 2f/4f, 2f/3f,
                -0.5f, -0.5f, -0.5f,0f, 1f, 0f, 1f/4f, 2f/3f,

                // hata
                 0.5f, 0.5f, -0.5f, 0f, 0f, 1f, 2f/4f, 1f/3f,
                -0.5f, 0.5f, -0.5f, 0f, 0f, 1f, 1f/4f, 1f/3f,
                -0.5f, -0.5f, -0.5f,0f, 0f, 1f, 1f/4f, 2f/3f,
                0.5f, -0.5f, -0.5f,0f, 0f, 1f, 2f/4f, 2f/3f,

                // jobb fele
                 0.5f, 0.5f, 0.5f, -1f, 0f, 0f, 3f/4f, 1f/3f,
                0.5f, 0.5f, -0.5f,-1f, 0f, 0f, 2f/4f, 1f/3f,
                0.5f, -0.5f, -0.5f, -1f, 0f, 0f, 2f/4f, 2f/3f,
                0.5f, -0.5f, 0.5f, -1f, 0f, 0f, 3f/4f, 2f/3f,
            };

            float[] colorArray = new float[] {
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,

                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,

                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,

                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,

                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,

                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
                0.0f, 0.0f, 0.0f, 1.0f,
            };

            uint[] indexArray = new uint[] {
                0, 2, 1,
                0, 3, 2,

                4, 6, 5,
                4, 7, 6,

                8, 10, 9,
                10, 8, 11,

                12, 13, 14,
                12, 14, 15,

                17, 19, 16,
                17, 18, 19,

                20, 21, 22,
                20, 22, 23
            };

            var skyboxImageResult = ReadTextureImage("skybox.png");

            return CreateGlObjectFromDescriptions(Gl, vertexArray, colorArray, indexArray, skyboxImageResult);
        }

        private static unsafe ImageResult ReadTextureImage(string textureName)
        {
            ImageResult result;

            using (Stream skyBoxStream = typeof(GlObject).Assembly.GetManifestResourceStream("GrafikaSzemi.Resources." + textureName))
            {
                result = ImageResult.FromStream(skyBoxStream, ColorComponents.RedGreenBlueAlpha);
            }

            return result;
        }

        public static GlObject CreateDisc(GL Gl, float r, float g, float b)
        {
            const int Sides = 32;
            var vertices = new List<float> { 0, 0, 0, 0, 1, 0 };
            var colors = new List<float> { r, g, b, 1 };
            var indices = new List<uint>();

            for (int i = 0; i < Sides; ++i)
            {
                float angle = 2 * MathF.PI * i / Sides;
                vertices.AddRange([0.5f * MathF.Cos(angle), 0, -0.5f * MathF.Sin(angle), 0, 1, 0]);
                colors.AddRange([r, g, b, 1]);
                indices.AddRange([0, (uint)(i + 1), (uint)((i + 1) % Sides + 1)]);
            }

            return CreateGlObjectFromDescriptions(Gl, vertices.ToArray(), colors.ToArray(), indices.ToArray());
        }

        internal static unsafe GlObject CreateGlObjectFromDescriptions(GL Gl, float[] vertexArray, float[] colorArray, uint[] indexArray, ImageResult textureImage = null)
        {
            uint vao = Gl.GenVertexArray();
            Gl.BindVertexArray(vao);

            uint offsetPos = 0;
            uint offsetNormal = offsetPos + (3 * sizeof(float));
            uint offsetTexture = offsetNormal + (3 * sizeof(float));
            uint vertexSize = textureImage == null ? offsetTexture : offsetTexture + (2 * sizeof(float));

            uint vertices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, vertices);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)vertexArray.AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetPos);
            Gl.EnableVertexAttribArray(0);
            Gl.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, true, vertexSize, (void*)offsetNormal);
            Gl.EnableVertexAttribArray(2);

            if (textureImage != null)
            {
                Gl.VertexAttribPointer(3, 2, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetTexture);
                Gl.EnableVertexAttribArray(3);
            }

            Gl.BindBuffer(GLEnum.ArrayBuffer, 0);

            uint colors = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, colors);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)colorArray.AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 0, null);
            Gl.EnableVertexAttribArray(1);
            Gl.BindBuffer(GLEnum.ArrayBuffer, 0);

            uint indices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            Gl.BufferData(GLEnum.ElementArrayBuffer, (ReadOnlySpan<uint>)indexArray.AsSpan(), GLEnum.StaticDraw);
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);
            Gl.BindVertexArray(0);

            uint? texture = null;
            if (textureImage != null)
            {
                // textura
                texture = Gl.GenTexture();
                // textura 0 aktivalasa
                Gl.ActiveTexture(TextureUnit.Texture0);
                // textura 0-hoz valo osszekeotese
                Gl.BindTexture(TextureTarget.Texture2D, texture.Value);

                var textureBytes = (ReadOnlySpan<byte>)(textureImage.Data.AsSpan());

                Gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba, (uint)textureImage.Width, (uint)textureImage.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, textureBytes);

                Gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.Repeat);
                Gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.Repeat);
                Gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
                Gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
                // textura lecsatolasa
                Gl.BindTexture(TextureTarget.Texture2D, 0);
            }

            return new GlObject(Gl, vao, vertices, colors, texture, indices, (uint)indexArray.Length);
        }

        private GlObject(GL Gl, uint vao, uint vertices, uint colors, uint? texture, uint indices, uint indexArrayLength)
        {
            this.Gl = Gl;
            this.vao = vao;
            this.vertices = vertices;
            this.colors = colors;
            this.texture = texture;
            this.indices = indices;
            this.indexArrayLength = indexArrayLength;
        }

        public void Dispose()
        {
            if (disposedValue)
                return;
            Gl.DeleteBuffer(vertices);
            Gl.DeleteBuffer(colors);
            Gl.DeleteBuffer(indices);
            Gl.DeleteVertexArray(vao);
            if (texture.HasValue)
                Gl.DeleteTexture(texture.Value);
            disposedValue = true;
        }

        internal unsafe void Draw()
        {
            Gl.BindVertexArray(vao);
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            Gl.DrawElements(PrimitiveType.Triangles, indexArrayLength, DrawElementsType.UnsignedInt, null);
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);
            Gl.BindVertexArray(0);
        }
    }
}
