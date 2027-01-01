// Lit les fichiers du dossier export : JSON et modeles glTF binaires (.glb). Aucun lien avec Unity.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Sahel
{
	public static class Json // objets -> Dictionary, listes -> List, nombres -> double
	{
		public static Dictionary<string, object> Lire(string t) { int i = 0; return (Dictionary<string, object>)Valeur(t, ref i); }

		public static double[] Nombres(object o) // met a plat les listes de listes
		{
			var R = new List<double>();
			void Plat(object x) { if (x is List<object> L) foreach (object y in L) Plat(y); else R.Add((double)x); }
			Plat(o);
			return R.ToArray();
		}

		static void Blanc(string t, ref int i) { while (i < t.Length && t[i] <= ' ') ++i; }

		static object Valeur(string t, ref int i)
		{
			Blanc(t, ref i);
			char c = t[i];
			if (c == '{')
			{
				var D = new Dictionary<string, object>();
				++i;
				for (Blanc(t, ref i); t[i] != '}'; Blanc(t, ref i))
				{
					if (t[i] == ',') { ++i; continue; }
					string k = Texte(t, ref i);
					Blanc(t, ref i);
					++i; // :
					D[k] = Valeur(t, ref i);
				}
				++i;
				return D;
			}
			if (c == '[')
			{
				var L = new List<object>();
				++i;
				for (Blanc(t, ref i); t[i] != ']'; Blanc(t, ref i))
				{
					if (t[i] == ',') { ++i; continue; }
					L.Add(Valeur(t, ref i));
				}
				++i;
				return L;
			}
			if (c == '"') return Texte(t, ref i);
			if (c == 't') { i += 4; return true; }
			if (c == 'f') { i += 5; return false; }
			if (c == 'n') { i += 4; return null; }
			int d = i;
			while (i < t.Length && "+-.0123456789eE".IndexOf(t[i]) >= 0) ++i;
			if (i == d) throw new FormatException("JSON illisible au caractere " + i);
			return double.Parse(t.Substring(d, i - d), CultureInfo.InvariantCulture);
		}

		static string Texte(string t, ref int i)
		{
			var s = new StringBuilder();
			for (++i; t[i] != '"'; ++i)
			{
				if (t[i] != '\\') { s.Append(t[i]); continue; }
				char c = t[++i];
				if (c == 'u') { s.Append((char)Convert.ToInt32(t.Substring(i + 1, 4), 16)); i += 4; }
				else s.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c);
			}
			++i;
			return s.ToString();
		}
	}

	public class Morceau // une matiere d un modele ; les tableaux absents sont null
	{
		public string matiere;
		public float[] V, N, U, U1, U2, C;
		public int[] I;
	}

	public class Modele3D { public string nom; public List<Morceau> morceaux = new List<Morceau>(); }

	public static class Glb
	{
		public static List<Modele3D> Lire(string fichier)
		{
			byte[] b = File.ReadAllBytes(fichier);
			if (BitConverter.ToUInt32(b, 0) != 0x46546C67) throw new InvalidDataException(fichier + " n est pas un .glb");
			int n = BitConverter.ToInt32(b, 12), bin = 28 + n;
			var J = Json.Lire(Encoding.UTF8.GetString(b, 20, n));
			List<object> acces = Liste(J, "accessors"), vues = Liste(J, "bufferViews"), mailles = Liste(J, "meshes"), matieres = Liste(J, "materials");

			T[] Tableau<T>(double qui, int octets)
			{
				var a = (Dictionary<string, object>)acces[(int)qui];
				var v = (Dictionary<string, object>)vues[(int)(double)a["bufferView"]];
				string type = (string)a["type"];
				int k = type == "SCALAR" ? 1 : type[3] - '0', genre = (int)(double)a["componentType"];
				int debut = bin + (int)Nombre(v, "byteOffset") + (int)Nombre(a, "byteOffset"), nb = (int)(double)a["count"] * k;
				if (genre == 5123) // indices courts
				{
					var R = new int[nb];
					for (int i = 0; i < nb; ++i) R[i] = BitConverter.ToUInt16(b, debut + i * 2);
					return (T[])(object)R;
				}
				if (genre != 5125 && genre != 5126) throw new NotSupportedException(fichier + " : nombres de genre " + genre);
				var S = new T[nb];
				int ecart = (int)Nombre(v, "byteStride"), ligne = k * octets;
				if (ecart == 0 || ecart == ligne) Buffer.BlockCopy(b, debut, S, 0, nb * octets);
				else for (int i = 0; i < nb / k; ++i) Buffer.BlockCopy(b, debut + i * ecart, S, i * ligne, ligne); // donnees entrelacees
				return S;
			}

			var Sortie = new List<Modele3D>();
			foreach (object o in Liste(J, "nodes"))
			{
				var nd = (Dictionary<string, object>)o;
				if (!nd.ContainsKey("mesh")) continue;
				var m = (Dictionary<string, object>)mailles[(int)(double)nd["mesh"]];
				double[] pos = nd.ContainsKey("translation") ? Json.Nombres(nd["translation"]) : new double[3];
				var M = new Modele3D { nom = (string)(nd.ContainsKey("name") ? nd["name"] : m["name"]) };
				foreach (object p0 in Liste(m, "primitives"))
				{
					var p = (Dictionary<string, object>)p0;
					var A = (Dictionary<string, object>)p["attributes"];
					float[] Lu(string c) => A.ContainsKey(c) ? Tableau<float>((double)A[c], 4) : null;
					var q = new Morceau { V = Lu("POSITION"), N = Lu("NORMAL"), U = Lu("TEXCOORD_0"), U1 = Lu("TEXCOORD_1"), U2 = Lu("TEXCOORD_2"), C = Lu("COLOR_0") };
					for (int i = 0; i < q.V.Length; ++i) q.V[i] += (float)pos[i % 3];
					if (p.ContainsKey("indices")) q.I = Tableau<int>((double)p["indices"], 4);
					else { q.I = new int[q.V.Length / 3]; for (int i = 0; i < q.I.Length; ++i) q.I[i] = i; }
					if (p.ContainsKey("material")) q.matiere = (string)((Dictionary<string, object>)matieres[(int)(double)p["material"]])["name"];
					M.morceaux.Add(q);
				}
				Sortie.Add(M);
			}
			return Sortie;
		}

		static List<object> Liste(Dictionary<string, object> D, string k) => D.ContainsKey(k) ? (List<object>)D[k] : new List<object>();
		static double Nombre(Dictionary<string, object> D, string k) => D.ContainsKey(k) ? (double)D[k] : 0;
	}
}
