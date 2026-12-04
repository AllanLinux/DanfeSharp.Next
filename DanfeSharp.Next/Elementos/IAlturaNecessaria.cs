namespace DanfeSharp.Next
{
    /// <summary>
    /// Elemento que pode precisar de mais altura que a da linha para mostrar todo o conteúdo sem reduzir a fonte
    /// abaixo dos mínimos do MOC 7.0 Anexo II, item 3.7 ("o conteúdo dos campos poderá ser impresso em mais de uma
    /// linha", item 3.1).
    /// </summary>
    internal interface IAlturaNecessaria
    {
        /// <summary>
        /// Altura necessária na largura informada; 0 quando a altura da linha basta.
        /// </summary>
        float AlturaNecessaria(float largura);
    }
}
