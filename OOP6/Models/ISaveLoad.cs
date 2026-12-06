using System.IO;
using System.Threading.Tasks;

namespace OOP6.Models;

public interface ISaveLoad
{
	// data содержит остаток первой строки после типа объекта.
	// Группа дочитывает остальные строки через reader и создаёт детей через factory.
	Task Load(string data, TextReader reader, ShapeFactory factory);

	// Один счётчик передаётся по ссылке всем группам, включая вложенные.
	void Save(TextWriter writer, ref int groupNumber);
}
