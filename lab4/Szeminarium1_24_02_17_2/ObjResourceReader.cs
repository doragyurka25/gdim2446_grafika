using Silk.NET.Maths;
using Silk.NET.OpenGL;
using System.Globalization;

namespace Szeminarium1_24_02_17_2
{
    internal class ObjResourceReader
    {
        private struct FaceVertex
        {
            public int PositionIndex;
            public int TexCoordIndex;
            public int NormalIndex;

            //egyetlen sor harom indexet tartalmazza
            //Position-, TextCoord- es NormalIndex
            public FaceVertex(int positionIndex, int texCoordIndex, int normalIndex)
            {
                PositionIndex = positionIndex;
                TexCoordIndex = texCoordIndex;
                NormalIndex = normalIndex;
            }
        }
        public static GlObject CreateSatelliteWithColor(GL Gl, float[] faceColor)
            => CreateObjectFromResource(Gl, "Szeminarium1_24_02_17_2.Resources.satellite_obj.obj", faceColor);


        public static GlObject CreateObjectFromResource(GL Gl, string resourceName, float[] faceColor)
        {
            uint vao = Gl.GenVertexArray();
            Gl.BindVertexArray(vao);

            ReadObjDataForSatellite(resourceName, out List<float[]> objVertices, out List<float[]> objNormals, out List<FaceVertex[]> objFaces);

            List<float> glVertices = new List<float>();
            List<float> glColors = new List<float>();
            List<uint> glIndices = new List<uint>();

            CreateGlArraysFromObjArrays(faceColor, objVertices, objNormals, objFaces, glVertices, glColors, glIndices);

            return CreateOpenGlObject(Gl, vao, glVertices, glColors, glIndices);
        }

        private static unsafe GlObject CreateOpenGlObject(GL Gl, uint vao, List<float> glVertices, List<float> glColors, List<uint> glIndices)
        {
            uint offsetPos = 0;
            uint offsetNormal = offsetPos + (3 * sizeof(float));
            uint vertexSize = offsetNormal + (3 * sizeof(float));

            uint vertices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, vertices);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)glVertices.ToArray().AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetPos);
            Gl.EnableVertexAttribArray(0);

            Gl.EnableVertexAttribArray(2);
            Gl.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetNormal);

            uint colors = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ArrayBuffer, colors);
            Gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)glColors.ToArray().AsSpan(), GLEnum.StaticDraw);
            Gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 0, null);
            Gl.EnableVertexAttribArray(1);

            uint indices = Gl.GenBuffer();
            Gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            Gl.BufferData(GLEnum.ElementArrayBuffer, (ReadOnlySpan<uint>)glIndices.ToArray().AsSpan(), GLEnum.StaticDraw);

            // release array buffer
            Gl.BindBuffer(GLEnum.ArrayBuffer, 0);
            uint indexArrayLength = (uint)glIndices.Count;

            return new GlObject(vao, vertices, colors, indices, indexArrayLength, Gl);
        }

        //itt alakitom at a .obj-t opengl kompatibilis alakra
        private static void CreateGlArraysFromObjArrays(float[] faceColor, List<float[]> objVertices, List<float[]> objNormals, List<FaceVertex[]> objFaces, List<float> glVertices, List<float> glColors, List<uint> glIndices)
        {
            Dictionary<string, int> glVertexIndices = new Dictionary<string, int>();

            //vegigfutok az objecteken
            foreach (var objFace in objFaces)
            {
                var aObjVertex = objVertices[objFace[0].PositionIndex - 1];
                var a = new Vector3D<float>(aObjVertex[0], aObjVertex[1], aObjVertex[2]);
                var bObjVertex = objVertices[objFace[1].PositionIndex - 1];
                var b = new Vector3D<float>(bObjVertex[0], bObjVertex[1], bObjVertex[2]);
                var cObjVertex = objVertices[objFace[2].PositionIndex - 1];
                var c = new Vector3D<float>(cObjVertex[0], cObjVertex[1], cObjVertex[2]);

                // az elso harom csucs lesz a fallback
                var fallbackNormal = Vector3D.Normalize(Vector3D.Cross(b - a, c - a));

                // process 3 vertices
                for (int i = 1; i < objFace.Length - 1; ++i)
                {
                    FaceVertex[] tri = [objFace[0], objFace[i], objFace[i + 1]];

                    foreach (var faceVertex in tri)
                    {
                        var objVertex = objVertices[faceVertex.PositionIndex - 1];

                        Vector3D<float> normal;
                        if (faceVertex.NormalIndex > 0 && faceVertex.NormalIndex <= objNormals.Count)
                        {
                            var n = objNormals[faceVertex.NormalIndex - 1];
                            normal = Vector3D.Normalize(new Vector3D<float>(n[0], n[1], n[2]));
                        }
                        else
                        {
                            normal = fallbackNormal;
                        }

                        List<float> glVertex = new List<float>();
                        glVertex.AddRange(objVertex);
                        glVertex.Add(normal.X);
                        glVertex.Add(normal.Y);
                        glVertex.Add(normal.Z);

                        var glVertexStringKey = string.Join(" ", glVertex);
                        if (!glVertexIndices.ContainsKey(glVertexStringKey))
                        {
                            glVertices.AddRange(glVertex);
                            glColors.AddRange(faceColor);
                            glVertexIndices.Add(glVertexStringKey, glVertexIndices.Count);
                        }

                        glIndices.Add((uint)glVertexIndices[glVertexStringKey]);
                    }
                }
            }
        }

        private static unsafe void ReadObjDataForSatellite(string resourceName, out List<float[]> objVertices, out List<float[]> objNormals, out List<FaceVertex[]> objFaces)
        {
            objVertices = new List<float[]>();
            objNormals = new List<float[]>();
            objFaces = new List<FaceVertex[]>();

            Stream? objStream = typeof(ObjResourceReader).Assembly.GetManifestResourceStream(resourceName);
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
                    if (parts.Length == 0)
                        continue;

                    var lineClassifier = parts[0];
                    var lineData = parts[1..];

                    switch (lineClassifier)
                    {
                        case "v":
                            float[] vertex = new float[3];
                            for (int i = 0; i < 3; ++i)
                                vertex[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objVertices.Add(vertex);
                            break;

                        case "vn":
                            float[] normal = new float[3];
                            for (int i = 0; i < 3; ++i)
                                normal[i] = float.Parse(lineData[i], CultureInfo.InvariantCulture);
                            objNormals.Add(normal);
                            break;

                        case "f":
                            List<FaceVertex> faceVertices = new List<FaceVertex>();
                            foreach (var token in lineData)
                            {
                                faceVertices.Add(ParseFaceVertex(token));
                            }
                            objFaces.Add(faceVertices.ToArray());
                            break;
                    }
                }
            }
        }
        private static FaceVertex ParseFaceVertex(string token)
        {
            // Támogatott formátumok: "v", "v/vt", "v//vn", "v/vt/vn"
            var indices = token.Split('/');

            int posIndex = int.Parse(indices[0], CultureInfo.InvariantCulture);
            int texIndex = (indices.Length > 1 && int.TryParse(indices[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int vt)) ? vt : 0;
            int normIndex = (indices.Length > 2 && int.TryParse(indices[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int vn)) ? vn : 0;

            return new FaceVertex(posIndex, texIndex, normIndex);
        }
    }
}