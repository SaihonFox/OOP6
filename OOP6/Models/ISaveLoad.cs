using System.IO;

namespace OOP6.Models;

public interface ISaveLoad
{
	void Load(string data, TextReader reader, ShapeFactory factory);

	void Save(TextWriter writer, ref int groupNumber);
}