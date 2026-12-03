using System.Diagnostics;
using System.IO;

namespace DanfeSharp.Next.Test
{
    public static class Extentions
    {
        public const string OutputDirectoryName = "Output";

        public static void SalvarTestPdf(this DanfeSharp.Next.Danfe d, string outputName = null)
        {
            if (!Directory.Exists(OutputDirectoryName)) Directory.CreateDirectory(OutputDirectoryName);

            if (outputName == null) outputName = new StackTrace().GetFrame(1).GetMethod().Name;

            d.Salvar(Path.Combine(OutputDirectoryName, outputName + ".pdf"));
        }
    }
}
