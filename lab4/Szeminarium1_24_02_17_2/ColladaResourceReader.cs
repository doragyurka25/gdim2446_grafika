using Silk.NET.Maths;
using Silk.NET.OpenGL;
using System.Globalization;
using System.Xml;

namespace Szeminarium1_24_02_17_2
{
    internal class ColladaResourceReader
    {
        private const string ColladaNamespaceUrl = "http://www.collada.org/2005/11/COLLADASchema";

        public static unsafe GlObject CreateFromResource(GL gl, string resourceName, float[]? fallbackColor = null)
        {
            // beolvasom a csucspontokat, normalisokat es a haromszog-indexeket, ill. az i=opc duffuz szint
            ReadColladaMesh(resourceName, out List<Vector3D<float>> positions, out List<Vector3D<float>> normals, out List<(uint posIdx, uint normIdx)> triangleVertexIndices, out float[]? diffuseColor, out Matrix4X4<float> transform);
            // ha nincs szin akkor fallbackColor, ha az sincs akk egy random kek
            float[] color = diffuseColor ?? fallbackColor ?? [0.137255f, 0.403922f, 0.870588f, 1.0f];

            List<float> glVertices = new();
            List<float> glColors = new();
            List<uint> glIndices = new();

            BuildGlArrays(positions, normals, triangleVertexIndices,transform, color, glVertices, glColors, glIndices);

            uint vao = gl.GenVertexArray();
            gl.BindVertexArray(vao);

            return CreateOpenGlObject(gl, vao, glVertices, glColors, glIndices);
        }

        private static Matrix4X4<float> ReadTransform(XmlDocument doc, XmlNamespaceManager ns)
        {
            Matrix4X4<float> m = Matrix4X4<float>.Identity;
            XmlNode? node = doc.SelectSingleNode("//c:library_visual_scenes/c:visual_scene/c:node", ns); //megkeressuk
            if(node == null)
            {
                return m;
            }

            //vegigmegyek egy <node> osszes gyereken
            foreach(XmlNode child in node.ChildNodes)
            {
                float[] v = ParseFloatArray(child.InnerText);

                //a szoveget atalakitja egy float tombbe
                if(child.LocalName == "matrix" && v.Length >= 16)
                {
                    //a COLLADA fajlban sorfolytonosan van a matrix, ezert fel kell epiteni egy 4X4-es matrixot
                    var rowMajor = new Matrix4X4<float>(
                        v[0], v[1], v[2], v[3],
                        v[4], v[5], v[6], v[7],
                        v[8], v[9], v[10], v[11],
                        v[12], v[13], v[14], v[15]);
                        //a transzformalassal pedig opengl megfelelo 4X4es matrixot csinalok
                    m = Matrix4X4.Transpose(rowMajor) * m;
                } 
                else if (child.LocalName == "translate" && v.Length >= 3) //eltolasi matrixot keszitek
                    m = Matrix4X4.CreateTranslation(v[0], v[1], v[2]) * m;
                else if (child.LocalName == "scale" && v.Length >= 3)// skalazasi matrix
                    m = Matrix4X4.CreateScale(v[0], v[1], v[2]) * m;
                 else if (child.LocalName == "rotate" && v.Length >= 4) // elforhatasi matrix
                    m = Matrix4X4.CreateFromAxisAngle(Vector3D.Normalize(new Vector3D<float>(v[0], v[1], v[2])), Scalar.DegreesToRadians(v[3])) * m;
            }

            return m;
        }

        private static void ReadColladaMesh(string resourceName, out List<Vector3D<float>> positions, out List<Vector3D<float>> normals, out List<(uint posIdx, uint normIdx)> triangleVertexIndices, out float[]? diffuseColor, out Matrix4X4<float> transform)
        {
            positions = new List<Vector3D<float>>();
            normals = new List<Vector3D<float>>();
            triangleVertexIndices = new List<(uint posIdx, uint normIdx)>();
            diffuseColor = null;

            Stream? stream = typeof(ColladaResourceReader).Assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                throw new FileNotFoundException("Resource not found");
            }

            XmlDocument doc = new();
            using (stream)
            {
                doc.Load(stream);
            }

            XmlNamespaceManager ns = new(doc.NameTable);
            ns.AddNamespace("c", ColladaNamespaceUrl);

            transform = ReadTransform(doc, ns);

            //megprobalja kiolvasni a phong shader diffuz szinet
            XmlNode? diffuseNode = doc.SelectSingleNode("//c:library_effects/c:effect/c:profile_COMMON/c:technique/c:phong/c:diffuse/c:color", ns);
            if (diffuseNode?.InnerText is string colorText)
            {
                //ha van legalabb harom szam(R,G,B) akkor eltaroljuk
                float[] parsed = ParseFloatArray(colorText);
                if (parsed.Length >= 3)
                {
                    float alpha = parsed.Length >= 4 ? parsed[3] : 1.0f;
                    diffuseColor = [parsed[0], parsed[1], parsed[2], alpha];
                }
            }

            //megkeresem az elso mesh node-ot, mert a mesh node-oknak vannak <source> blokkjai
            XmlNode? meshNode = doc.SelectSingleNode("//c:library_geometries/c:geometry/c:mesh", ns);
            if (meshNode == null)
            {
                throw new InvalidDataException("No <mesh> found in COLLADA document.");
            }

            //geometriat es nyers adattomboket probalunk meg itt kiszedni
            Dictionary<string, float[]> floatSources = new();
            XmlNodeList? sourceNodes = meshNode.SelectNodes("c:source", ns); // tobb <source> elemet tartalmazhat
            if (sourceNodes != null)
            {
                //vegigmegyunk ezeken
                foreach (XmlNode srcNode in sourceNodes)
                {
                    //id alapjan kiszedjuk
                    string? srcId = srcNode.Attributes?["id"]?.Value;
                    //a stringet float-ra alakitjuk es elmentem a floatSources dictionarybe
                    XmlNode? arrayNode = srcNode.SelectSingleNode("c:float_array", ns);
                    if (!string.IsNullOrEmpty(srcId) && arrayNode != null)
                    {
                        floatSources[srcId] = ParseFloatArray(arrayNode.InnerText);
                    }
                }
            }

            //COLLADA-ban a <triangles> eloszor erre a <vertices> cuccra hivatkozik
            Dictionary<string, string> vertexIdToPositionSourceId = new();
            XmlNodeList? verticesNodes = meshNode.SelectNodes("c:vertices", ns);
            if (verticesNodes != null)
            {
                //ha letezik akkor vegigfutunk ezeken
                foreach (XmlNode vNode in verticesNodes)
                {
                    //id szerint kiszedjuk oket
                    string? vId = vNode.Attributes?["id"]?.Value;
                    //a POSITION attributumu <input> elem <source> erteket szedem ki 
                    XmlNode? posInput = vNode.SelectSingleNode("c:input[@semantic='POSITION']", ns);
                    string? posSource = posInput?.Attributes?["source"]?.Value?.TrimStart('#');//levagjuk az elejerol a #-et
                    if (!string.IsNullOrEmpty(vId) && !string.IsNullOrEmpty(posSource))
                    {
                        //elmentem
                        vertexIdToPositionSourceId[vId] = posSource;
                    }
                }
            }

            XmlNodeList? triangleNodes = meshNode.SelectNodes("c:triangles", ns);
            if (triangleNodes == null || triangleNodes.Count == 0)
                throw new InvalidDataException("No <triangles> found in COLLADA <mesh>.");

            foreach (XmlNode triNode in triangleNodes)
            {
                //minden <triangles> node-ban kiolvassuk az input es a p elemet
                XmlNodeList? inputs = triNode.SelectNodes("c:input", ns);
                XmlNode? pNode = triNode.SelectSingleNode("c:p", ns);
                if (inputs == null || inputs.Count == 0 || pNode == null)
                    continue;

                int vertexOffset = -1;
                int normalOffset = -1;
                string? posSourceId = null;
                string? normSourceId = null;
                int maxOffset = 0;

                foreach (XmlNode inp in inputs)
                {
                    string? semantic = inp.Attributes?["semantic"]?.Value;
                    string? sourceId = inp.Attributes?["source"]?.Value?.TrimStart('#');
                    int offset = int.Parse(inp.Attributes?["offset"]?.Value ?? "0", CultureInfo.InvariantCulture);
                    if (offset > maxOffset) maxOffset = offset;

                    //ha vertex akkor eltaroljuk az offsetet
                    //es eltaroljuk az ezelott felepitett dictionaryben
                    if (semantic == "VERTEX" && !string.IsNullOrEmpty(sourceId))
                    {
                        vertexOffset = offset;
                        if (vertexIdToPositionSourceId.TryGetValue(sourceId, out string? resolvedPosId))
                            posSourceId = resolvedPosId;
                        else
                            posSourceId = sourceId;
                    }
                    //normal esetben csak eltolas
                    else if (semantic == "NORMAL" && !string.IsNullOrEmpty(sourceId))
                    {
                        normalOffset = offset;
                        normSourceId = sourceId;
                    }
                }

                if (vertexOffset < 0 || string.IsNullOrEmpty(posSourceId) || !floatSources.TryGetValue(posSourceId, out float[]? posArray))
                    continue;

                //harmasaval lepkedve objektumokka alakiom a koordinatakat, mert a GlObjectsben Vecotr3D van
                if (positions.Count == 0)
                {
                    for (int i = 0; i + 2 < posArray.Length; i += 3)
                    {
                        positions.Add(new Vector3D<float>(posArray[i], posArray[i + 1], posArray[i + 2]));
                    }
                }

                //ugyanilyen atalakitas kell a normals listaval is ha van
                float[]? normArray = null;
                if (normalOffset >= 0 && !string.IsNullOrEmpty(normSourceId) && floatSources.TryGetValue(normSourceId, out float[]? nArr))
                {
                    normArray = nArr;
                    if (normals.Count == 0)
                    {
                        for (int i = 0; i + 2 < normArray.Length; i += 3)
                        {
                            normals.Add(new Vector3D<float>(normArray[i], normArray[i + 1], normArray[i + 2]));
                        }
                    }
                }

                // a p elem egy sima szamsor es ezt at kell alakitanom haromszogekke
                int stride = maxOffset + 1; // csucs lepeskoze, vagyis minden hanyadik csp tart. a megadott rawIndices tombhoz
                int[] rawIndices = ParseIntArray(pNode.InnerText);

                int vertexCountInP = rawIndices.Length / stride;// hany csp van a p-ben
                for (int i = 0; i + 2 < vertexCountInP; i += 3)
                {
                    for(int k=0;k<3;k++){
                        int baseIdx = (i + k) * stride;
                        uint pIdx = (uint)rawIndices[baseIdx + vertexOffset];
                        uint nIdx = normalOffset >= 0 ? (uint)rawIndices[baseIdx + normalOffset] : 0u;
                        triangleVertexIndices.Add((pIdx, nIdx));
                    }
                }
            }
        }

        private static void BuildGlArrays(
            List<Vector3D<float>> positions,
                List<Vector3D<float>> normals,
                List<(uint posIdx, uint normIdx)> triangleVertexIndices,
                Matrix4X4<float> transform,
                float[] color,
                List<float> glVertices,
                List<float> glColors,
                List<uint> glIndices)
            {
            uint nextIndex = 0;

            foreach (var (posIdx, normIdx) in triangleVertexIndices)
            {
                Vector3D<float> pos = Vector3D.Transform(positions[(int)posIdx], transform) * 0.02f;
                Vector3D<float> norm = (normIdx < normals.Count)
                    ? Vector3D.Normalize(Vector3D.TransformNormal(normals[(int)normIdx], transform))
                    : Vector3D<float>.UnitY;

                glVertices.Add(pos.X);
                glVertices.Add(pos.Y);
                glVertices.Add(pos.Z);
                glVertices.Add(norm.X);
                glVertices.Add(norm.Y);
                glVertices.Add(norm.Z);

                glColors.AddRange(color);
                glIndices.Add(nextIndex++);
            }
        }

        private static unsafe GlObject CreateOpenGlObject(
            GL gl,
            uint vao,
            List<float> glVertices,
            List<float> glColors,
            List<uint> glIndices)
        {
            uint offsetPos = 0;
            uint offsetNormal = offsetPos + (3 * sizeof(float));
            uint vertexSize = offsetNormal + (3 * sizeof(float));

            uint vertices = gl.GenBuffer();
            gl.BindBuffer(GLEnum.ArrayBuffer, vertices);
            gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)glVertices.ToArray().AsSpan(), GLEnum.StaticDraw);
            gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetPos);
            gl.EnableVertexAttribArray(0);

            gl.VertexAttribPointer(2, 3, VertexAttribPointerType.Float, false, vertexSize, (void*)offsetNormal);
            gl.EnableVertexAttribArray(2);

            uint colors = gl.GenBuffer();
            gl.BindBuffer(GLEnum.ArrayBuffer, colors);
            gl.BufferData(GLEnum.ArrayBuffer, (ReadOnlySpan<float>)glColors.ToArray().AsSpan(), GLEnum.StaticDraw);
            gl.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 0, null);
            gl.EnableVertexAttribArray(1);

            uint indices = gl.GenBuffer();
            gl.BindBuffer(GLEnum.ElementArrayBuffer, indices);
            gl.BufferData(GLEnum.ElementArrayBuffer, (ReadOnlySpan<uint>)glIndices.ToArray().AsSpan(), GLEnum.StaticDraw);

            gl.BindBuffer(GLEnum.ArrayBuffer, 0);

            return new GlObject(vao, vertices, colors, indices, (uint)glIndices.Count, gl);
        }

        private static float[] ParseFloatArray(string text)
        {
            string[] tokens = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            float[] result = new float[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
            {
                result[i] = float.Parse(tokens[i], CultureInfo.InvariantCulture);
            }
            return result;
        }

        private static int[] ParseIntArray(string text)
        {
            string[] tokens = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            int[] result = new int[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
            {
                result[i] = int.Parse(tokens[i], CultureInfo.InvariantCulture);
            }
            return result;
        }
    }
}