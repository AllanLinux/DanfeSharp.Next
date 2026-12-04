static class Um
{
    public static void Executar(string xml)
    {
        try { using var d = new DanfeSharp.Next.CTe.Dacte(DanfeSharp.Next.CTe.DacteViewModelCreator.CriarDeArquivoXml(xml)); d.Gerar(); System.Console.WriteLine("OK"); }
        catch (System.Exception e) { System.Console.WriteLine(e); }
    }
}
