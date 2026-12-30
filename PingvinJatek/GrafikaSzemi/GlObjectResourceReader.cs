using Silk.NET.Maths;
using Silk.NET.OpenGL;
using StbImageSharp;
using System.Globalization;

namespace GrafikaSzemi
{
    internal class ObjectResourceReader
    {
        private struct FaceVertex
        {
            public int PositionIndex;
            public int TexCoordIndex;
            public int NormalIndex;

            // egyetlen csucs harom indexet tartalmazza:
            // Position-, TexCoord- es NormalIndex
            public FaceVertex(int positionIndex, int texCoordIndex, int normalIndex)
            {
                PositionIndex = positionIndex;
                TexCoordIndex = texCoordIndex;
                NormalIndex = normalIndex;
            }
        }

        private struct ObjFace
        {
            public FaceVertex[] Vertices;
            public string Material;

            public ObjFace(FaceVertex[] vertices, string material)
            {
                Vertices = vertices;
                Material = material;
            }
        }

        public static GlObject CreateObjectFromResource(GL Gl, string resourceName, float length, float yaw = 0, float roll = 0,
            bool onGround = false, string textureName = null, Vector3D<float>? color = null,
            string objectName = null, bool verticalCards = false)
        {
            ReadObjData(resourceName, objectName, out var objVertices, out var objTexCoords, out var objNormals, out var objFaces);

            // the trees are flat cards, we keep only the upright ones
            if (verticalCards)
                objFaces = objFaces.Where(IsUpright(objVertices)).ToList();

            RotateAndScale(objVertices, objNormals, objFaces, length, yaw, roll, onGround);

            ImageResult image = objTexCoords.Count > 0 ? ReadTexture(textureName) : null;

            List<float> glVertices = new List<float>();
            List<float> glColors = new List<float>();
            List<uint> glIndices = new List<uint>();

            CreateGlArraysFromObjArrays(color, verticalCards, image != null, objVertices, objTexCoords, objNormals, objFaces,
                glVertices, glColors, glIndices);

            return GlObject.CreateGlObjectFromDescriptions(Gl, glVertices.ToArray(), glColors.ToArray(), glIndices.ToArray(), image);
        }

        private static void ReadObjData(string resourceName, string objectName, out List<Vector3D<float>> objVertices,
            out List<float[]> objTexCoords, out List<Vector3D<float>> objNormals, out List<ObjFace> objFaces)
        {
            objVertices = new List<Vector3D<float>>();
            objTexCoords = new List<float[]>();
            objNormals = new List<Vector3D<float>>();
            objFaces = new List<ObjFace>();

            var currentObject = "";
            var currentMaterial = "";

            Stream objStream = typeof(ObjectResourceReader).Assembly.GetManifestResourceStream("GrafikaSzemi.Resources." + resourceName);
            if (objStream == null)
                throw new FileNotFoundException($"Embedded resource not found: {resourceName}");

            using (objStream)
            using (StreamReader objReader = new StreamReader(objStream))
            {
                while (!objReader.EndOfStream)
                {
                    var line = objReader.ReadLine()?.Trim();

                    if (string.IsNullOrEmpty(line) || line.StartsWith("#"))
                        continue;

                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    var lineClassifier = parts[0];
                    var lineData = parts[1..];

                    switch (lineClassifier)
                    {
                        case "v":
                            objVertices.Add(new Vector3D<float>(Parse(lineData[0]), Parse(lineData[1]), Parse(lineData[2])));
                            break;

                        case "vt":
                            objTexCoords.Add([Parse(lineData[0]), Parse(lineData[1])]);
                            break;

                        case "vn":
                            objNormals.Add(new Vector3D<float>(Parse(lineData[0]), Parse(lineData[1]), Parse(lineData[2])));
                            break;

                        case "o":
                            currentObject = lineData[0];
                            break;

                        case "usemtl":
                            currentMaterial = lineData[0];
                            break;

                        case "f":
                            if (objectName != null && currentObject != objectName)
                                break;

                            FaceVertex[] face = lineData.Select(ParseFaceVertex).ToArray();

                            // polygons are split into triangles
                            for (int i = 1; i < face.Length - 1; ++i)
                                objFaces.Add(new ObjFace([face[0], face[i], face[i + 1]], currentMaterial));
                            break;
                    }
                }
            }
        }

        private static FaceVertex ParseFaceVertex(string token)
        {
            // Tamogatott formatumok: "v", "v/vt", "v//vn", "v/vt/vn"
            var indices = token.Split('/');

            int posIndex = int.Parse(indices[0], CultureInfo.InvariantCulture);
            int texIndex = (indices.Length > 1 && int.TryParse(indices[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int vt)) ? vt : 0;
            int normIndex = (indices.Length > 2 && int.TryParse(indices[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int vn)) ? vn : 0;

            return new FaceVertex(posIndex, texIndex, normIndex);
        }

        private static Vector3D<float> FaceNormal(List<Vector3D<float>> objVertices, ObjFace face)
        {
            var a = objVertices[face.Vertices[0].PositionIndex - 1];
            var b = objVertices[face.Vertices[1].PositionIndex - 1];
            var c = objVertices[face.Vertices[2].PositionIndex - 1];

            var cross = Vector3D.Cross(b - a, c - a);
            return cross.Length > 0 ? Vector3D.Normalize(cross) : Vector3D<float>.UnitY;
        }

        private static Func<ObjFace, bool> IsUpright(List<Vector3D<float>> objVertices)
            => face => Math.Abs(FaceNormal(objVertices, face).Y) < 0.05f;

        // the downloaded models have different sizes and directions, so we unify them
        private static void RotateAndScale(List<Vector3D<float>> objVertices, List<Vector3D<float>> objNormals, List<ObjFace> objFaces,
            float length, float yaw, float roll, bool onGround)
        {
            var rotation = Matrix4X4.CreateRotationZ(roll * MathF.PI / 180) * Matrix4X4.CreateRotationY(yaw * MathF.PI / 180);

            for (int i = 0; i < objVertices.Count; ++i)
                objVertices[i] = Vector3D.Transform(objVertices[i], rotation);
            for (int i = 0; i < objNormals.Count; ++i)
                objNormals[i] = Vector3D.Transform(objNormals[i], rotation);

            var used = objFaces.SelectMany(f => f.Vertices).Select(v => objVertices[v.PositionIndex - 1]).ToList();
            var min = new Vector3D<float>(used.Min(p => p.X), used.Min(p => p.Y), used.Min(p => p.Z));
            var max = new Vector3D<float>(used.Max(p => p.X), used.Max(p => p.Y), used.Max(p => p.Z));

            var origin = (min + max) / 2;
            if (onGround)
                origin.Y = min.Y;
            float scale = length / Math.Max(max.X - min.X, max.Z - min.Z);

            for (int i = 0; i < objVertices.Count; ++i)
                objVertices[i] = (objVertices[i] - origin) * scale;
        }

        private static ImageResult ReadTexture(string textureName)
        {
            if (textureName == null)
                return null;

            using Stream stream = typeof(ObjectResourceReader).Assembly.GetManifestResourceStream("GrafikaSzemi.Resources." + textureName);
            return stream == null ? null : ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
        }

        // itt alakitom at a .obj-t opengl kompatibilis alakra
        private static void CreateGlArraysFromObjArrays(Vector3D<float>? color, bool verticalCards, bool textured,
            List<Vector3D<float>> objVertices, List<float[]> objTexCoords, List<Vector3D<float>> objNormals, List<ObjFace> objFaces,
            List<float> glVertices, List<float> glColors, List<uint> glIndices)
        {
            Dictionary<string, int> glVertexIndices = new Dictionary<string, int>();

            foreach (var objFace in objFaces)
            {
                // ha nincs normalis a fajlban, a haromszoge lesz a fallback
                var fallbackNormal = FaceNormal(objVertices, objFace);
                var faceColor = color ?? MaterialColor(objFace.Material);

                foreach (var faceVertex in objFace.Vertices)
                {
                    var position = objVertices[faceVertex.PositionIndex - 1];

                    var normal = fallbackNormal;
                    if (verticalCards)
                        normal = Vector3D<float>.UnitY;
                    else if (faceVertex.NormalIndex > 0 && faceVertex.NormalIndex <= objNormals.Count)
                        normal = Vector3D.Normalize(objNormals[faceVertex.NormalIndex - 1]);

                    List<float> glVertex = [position.X, position.Y, position.Z, normal.X, normal.Y, normal.Z];
                    if (textured)
                    {
                        var texCoord = objTexCoords[faceVertex.TexCoordIndex - 1];
                        glVertex.AddRange([texCoord[0], 1 - texCoord[1]]);
                    }

                    var key = string.Join(" ", glVertex) + " " + faceColor;
                    if (!glVertexIndices.ContainsKey(key))
                    {
                        glVertices.AddRange(glVertex);
                        glColors.AddRange([faceColor.X, faceColor.Y, faceColor.Z, 1f]);
                        glVertexIndices.Add(key, glVertexIndices.Count);
                    }

                    glIndices.Add((uint)glVertexIndices[key]);
                }
            }
        }

        // the mtl files are not used, the color comes from the material name
        private static Vector3D<float> MaterialColor(string material)
        {
            if (material.Contains("Beak")) return new(1f, 0.6f, 0.08f);
            if (material.Contains("Black") || material.Contains("eye")) return new(0.08f, 0.09f, 0.13f);
            if (material.Contains("White")) return new(0.95f, 0.95f, 0.93f);
            if (material.Contains("points")) return new(0.25f, 0.22f, 0.2f);
            if (material.StartsWith("seal")) return new(0.55f, 0.52f, 0.5f);
            return new(0.6f, 0.68f, 0.72f);
        }

        private static float Parse(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }
}
