using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;

namespace DanfeSharp.Next.NFSe
{
    /// <summary>
    /// Cria o modelo da DANFSe a partir do XML da NFS-e do padrão nacional (Sistema Nacional NFS-e).
    /// </summary>
    public static class DanfseViewModelCreator
    {
        /// <summary>
        /// Endereço de consulta pública da NFS-e codificado no QR Code da DANFSe.
        /// </summary>
        public const String UrlConsultaPublica = "https://www.nfse.gov.br/ConsultaPublica/?tpc=1&chave=";

        public static DanfseViewModel CriarDeArquivoXml(String caminho)
        {
            using (var sr = new StreamReader(caminho, true))
            {
                return CriarDeStringXml(sr.ReadToEnd());
            }
        }

        public static DanfseViewModel CriarDeArquivoXml(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));

            using (var sr = new StreamReader(stream, true))
            {
                return CriarDeStringXml(sr.ReadToEnd());
            }
        }

        public static DanfseViewModel CriarDeStringXml(String xml)
        {
            if (xml == null) throw new ArgumentNullException(nameof(xml));

            try
            {
                using (var reader = new StringReader(xml))
                {
                    return CreateFromXml((NotaFiscalServico)new XmlSerializer(typeof(NotaFiscalServico)).Deserialize(reader));
                }
            }
            catch (InvalidOperationException e)
            {
                if (e.InnerException is XmlException ex)
                    throw new Exception(String.Format("Não foi possível interpretar o Xml. Linha {0} Posição {1}.", ex.LineNumber, ex.LinePosition), e);

                throw new XmlException("O Xml não parece ser uma NFS-e do padrão nacional (NFSe).", e);
            }
        }

        public static DanfseViewModel CreateFromXml(NotaFiscalServico nfse)
        {
            var inf = nfse?.infNFSe ?? throw new ArgumentException("A NFS-e não possui o grupo infNFSe.", nameof(nfse));
            var dps = inf.DPS?.infDPS ?? throw new ArgumentException("A NFS-e não possui a DPS (infDPS).", nameof(nfse));

            var chave = inf.Id != null && inf.Id.StartsWith("NFS") ? inf.Id.Substring(3) : inf.Id;
            var ibsCbsDps = dps.IBSCBS;

            // indDest fica na raiz do infDPS (NT 009, item 2.11; XSD 1.02) ou, antes disso, no grupo IBSCBS. 0 = o destinatário é
            // o próprio tomador/adquirente; nesse caso a DANFSe leva só a frase da NT 008 (item 2.3.2 e nota 3) no quadro.
            var destinatarioProprioTomador = (Vazio(dps.indDest) ?? Vazio(ibsCbsDps?.indDest)) == "0";

            // NT 009 (itens 2.2 e 2.11): finNFSe e dest na raiz do infDPS; no leiaute anterior, dentro do grupo IBSCBS.
            var finalidade = dps.finNFSe ?? ibsCbsDps?.finNFSe;

            var m = new DanfseViewModel
            {
                ChaveAcesso = chave,
                Numero = inf.nNFSe,
                Competencia = Data(dps.dCompet),
                DataHoraEmissao = inf.dhProc?.DateTimeOffsetValue.DateTime,
                NumeroDps = dps.nDPS,
                SerieDps = dps.serie?.Trim(),
                DataHoraEmissaoDps = dps.dhEmi?.DateTimeOffsetValue.DateTime,
                Emitente = Descricao(dps.tpEmit.ToString(), TiposEmitente),
                Situacao = Descricao(inf.cStat.ToString(), Situacoes),
                Finalidade = finalidade == null ? null : Descricao(finalidade, Finalidades),
                MunicipioEmissor = Juntar(" - ", inf.xLocEmi ?? Municipios.Nome(dps.cLocEmi), Municipios.Uf(dps.cLocEmi)),
                AmbienteGerador = inf.ambGer,
                TipoAmbiente = dps.tpAmb,
                QrCode = String.IsNullOrWhiteSpace(chave) ? null : UrlConsultaPublica + chave,
                Prestador = Prestador(inf.emit, dps.prest),
                Tomador = Pessoa(dps.toma),
                Intermediario = Pessoa(dps.interm),
                Destinatario = destinatarioProprioTomador ? null : Pessoa(dps.dest ?? ibsCbsDps?.dest),
                DestinatarioProprioTomador = destinatarioProprioTomador,
                ExibirMunicipioEmissor = !(Vazio(dps.serv?.cServ?.cTribNac)?.StartsWith("99") ?? false),
                Especial = OperacaoEspecial(dps.serv?.cServ?.cTribNac),
            };

            PreencherServico(m, inf, dps);
            if (m.Especial) PreencherOperacaoEspecial(m, ibsCbsDps);
            PreencherTributacao(m, inf, dps);
            PreencherIbsCbs(m, inf.IBSCBS, ibsCbsDps);
            PreencherTotais(m, inf, dps);
            PreencherInformacoesComplementares(m, inf, dps);

            return m;
        }

        /// <summary>
        /// Novos fatos geradores do IBS e da CBS, que usam a DANFSe Especial: subitens 99.02 (bens imateriais), 99.03 (bens
        /// imóveis), 99.04 (bens móveis) e 99.05 (condomínios). O 99.01 (outros serviços sem ISSQN e ICMS) não é um deles
        /// (NT 007, item 3.a, e NT 008, seção 3).
        /// </summary>
        private static bool OperacaoEspecial(String cTribNac)
        {
            var c = Vazio(cTribNac);
            return c != null && (c.StartsWith("9902") || c.StartsWith("9903") || c.StartsWith("9904") || c.StartsWith("9905"));
        }

        #region Participantes

        private static ParticipanteNfseViewModel Prestador(EmitenteNFSe emit, PrestadorDps prest)
        {
            if (emit == null && prest == null) return null;

            var p = Pessoa(prest) ?? new ParticipanteNfseViewModel();

            // A DPS normalmente traz só o documento do prestador; nome e endereço vêm do emitente da NFS-e.
            // Telefone e e-mail vêm só da DPS (prest/fone e prest/email, NT 008), como na DANFSe do site.
            if (emit != null)
            {
                if (String.IsNullOrWhiteSpace(p.Documento)) p.Documento = Documento(emit.CNPJ, emit.CPF, null);
                p.InscricaoMunicipal = p.InscricaoMunicipal ?? emit.IM;
                p.Nome = p.Nome ?? emit.xNome;

                var e = emit.enderNac;
                if (e != null && prest?.end == null)
                {
                    p.Endereco = Juntar(", ", e.xLgr, e.nro, e.xCpl, e.xBairro);
                    p.Municipio = Juntar(" / ", Municipios.Nome(e.cMun), e.UF ?? Municipios.Uf(e.cMun));
                    p.CodigoIbgeCep = $"{CodigoIbge(e.cMun) ?? "-"} / {Cep(e.CEP) ?? "-"}";
                }
            }

            var reg = prest?.regTrib;
            p.SimplesNacional = reg?.opSimpNac == null ? null : Descricao(reg.opSimpNac, OpcoesSimplesNacional);
            p.RegimeApuracaoSimplesNacional = reg?.regApTribSN == null ? null : Descricao(reg.regApTribSN, RegimesApuracaoSimplesNacional);
            p.RegimeApuracaoIbsCbsSimplesNacional = Descricao(reg?.regApIBSCBSSN, RegimesApuracaoIbsCbsSimplesNacional);

            return p;
        }

        private static ParticipanteNfseViewModel Pessoa(PessoaDps pessoa)
        {
            if (pessoa == null) return null;

            var p = new ParticipanteNfseViewModel
            {
                Documento = Documento(pessoa.CNPJ, pessoa.CPF, pessoa.NIF),
                InscricaoMunicipal = pessoa.IM,
                // Telefone do exterior sai como informado: a máscara (DD) é brasileira.
                Telefone = pessoa.end?.endExt == null ? Formatador.FormatarTelefone(pessoa.fone) : pessoa.fone,
                Nome = pessoa.xNome,
                Email = pessoa.email,
            };

            var end = pessoa.end;
            if (end != null)
            {
                p.Endereco = Juntar(", ", end.xLgr, end.nro, end.xCpl, end.xBairro);

                if (end.endNac != null)
                {
                    p.Municipio = Juntar(" / ", Municipios.Nome(end.endNac.cMun), Municipios.Uf(end.endNac.cMun));
                    p.CodigoIbgeCep = $"{CodigoIbge(end.endNac.cMun) ?? "-"} / {Cep(end.endNac.CEP) ?? "-"}";
                }
                else if (end.endExt != null)
                {
                    p.Municipio = Juntar(" / ", end.endExt.xCidade, end.endExt.xEstProvReg, end.endExt.cPais);
                    p.CodigoIbgeCep = $"- / {end.endExt.cEndPost ?? "-"}";
                }
            }

            return p;
        }

        private static String Documento(String cnpj, String cpf, String nif)
        {
            if (!String.IsNullOrWhiteSpace(cnpj)) return Formatador.FormatarCnpj(cnpj.Trim());
            if (!String.IsNullOrWhiteSpace(cpf)) return Formatador.FormatarCpf(cpf.Trim());
            return String.IsNullOrWhiteSpace(nif) ? null : nif.Trim();
        }

        #endregion

        #region Serviço, tributação e totais

        private static void PreencherServico(DanfseViewModel m, InfNFSe inf, InfDps dps)
        {
            var serv = dps.serv;
            var c = serv?.cServ;

            var nacional = CodigoTributacaoNacional(c?.cTribNac) ?? "-";

            // A DANFSe Especial só tem o código e a descrição nacionais (NT 008, item 3.1.1).
            m.CodigoTributacao = m.Especial ? nacional : $"{nacional} / {Vazio(c?.cTribMun) ?? "-"}";
            m.CodigoNbs = CodigoNbs(c?.cNBS);
            m.DescricaoTributacaoNacional = Espacos(m.Especial ? inf.xTribNac : Vazio(inf.xTribMun) ?? inf.xTribNac);
            m.DescricaoNbs = Espacos(inf.xNBS);
            // O código pode vir com ou sem o zero à esquerda (07 na NT 008, 7 na NT 009).
            m.AtividadeSimplesNacional = Descricao(Vazio(c?.cAtvSN)?.TrimStart('0'), AtividadesSimplesNacional);
            m.DescricaoServico = EspacosPreservandoLinhas(c?.xDescServ);

            var local = serv?.locPrest;
            if (!String.IsNullOrWhiteSpace(local?.cLocPrestacao))
                m.LocalPrestacao = $"{inf.xLocPrestacao ?? Municipios.Nome(local.cLocPrestacao) ?? local.cLocPrestacao} / {Municipios.Uf(local.cLocPrestacao) ?? "-"} / -";
            else if (!String.IsNullOrWhiteSpace(local?.cPaisPrestacao))
                m.LocalPrestacao = $"- / - / {local.cPaisPrestacao}";
        }

        /// <summary>
        /// Quadros próprios da DANFSe Especial: imóveis, bens móveis e condomínios (NT 008, itens 3.1.2 a 3.1.4).
        /// </summary>
        private static void PreencherOperacaoEspecial(DanfseViewModel m, IbsCbsDps ib)
        {
            var imovel = ib?.imovel;
            if (imovel != null)
            {
                var cMun = Vazio(imovel.cMun);
                var loc = imovel.gLocacao;
                m.Imoveis = new ImoveisNfseViewModel
                {
                    Municipio = cMun == null ? null : $"{cMun} / {Municipios.Nome(cMun) ?? "-"} / {Municipios.Uf(cMun) ?? "-"}",
                    DataVencimentoOriginal = Data(loc?.dVencOrig),
                    PercentualCopropriedade = loc?.pCopropriedade,
                    ValorTotalOperacao = loc?.vTotOper,
                    DescontoIncondicionado = loc?.vDescIncondTot,
                    DescontoCondicionado = loc?.vDescCondTot,
                };
                m.Imoveis.Unidades.AddRange((imovel.gUnidImob ?? new List<UnidadeImobiliariaDps>()).Select(u => new UnidadeImobiliariaNfseViewModel
                {
                    CibOuEndereco = Vazio(u.cCIB) ?? EnderecoImovel(u.end),
                    InscricaoImobiliaria = Vazio(u.inscImobFisc),
                }));
            }

            if (ib?.bensMoveis != null)
                m.BensMoveis.AddRange(ib.bensMoveis.Select(b => new BemMovelNfseViewModel
                {
                    Ncm = Ncm(b.cNCMBemMovel),
                    Descricao = Espacos(b.xNCMBemMovel),
                    Quantidade = Vazio(b.qtdNCMBemMovel),
                }));

            var cond = ib?.condominios;
            if (cond != null)
            {
                m.Condominio = new CondominioNfseViewModel { DataVencimentoOriginal = Data(cond.dVencOrig) };
                m.Condominio.Cobrancas.AddRange((cond.gCobranca ?? new List<CobrancaCondominioDps>()).Select(c => new ValorCondominioNfseViewModel
                {
                    Tipo = Descricao(c.tpCobranca, TiposCobrancaCondominio),
                    Descricao = Espacos(c.xTpCobranca),
                    Valor = c.vCobranca,
                }));
                m.Condominio.Descontos.AddRange((cond.gDesconto ?? new List<DescontoCondominioDps>()).Select(d => new ValorCondominioNfseViewModel
                {
                    Tipo = Descricao(d.tpDesconto, TiposDescontoCondominio),
                    Descricao = Espacos(d.xTpDesconto),
                    Valor = d.vDesconto,
                }));
            }
        }

        /// <summary>
        /// Endereço do imóvel, ex.: Avenida Erasmo Braga, 11-A, Centro, CEP 12.345-578.
        /// </summary>
        private static String EnderecoImovel(EnderecoSimplesDps end)
        {
            if (end == null) return null;
            var cep = Cep(end.CEP) ?? Vazio(end.endExt?.cEndPost);
            return Juntar(", ", end.xLgr, end.nro, end.xCpl, end.xBairro, cep == null ? null : "CEP " + cep);
        }

        private static void PreencherTributacao(DanfseViewModel m, InfNFSe inf, InfDps dps)
        {
            var trib = dps.valores?.trib;
            var mun = trib?.tribMun;
            var valores = inf.valores;

            m.ExibirTributacaoMunicipal = mun != null && Vazio(mun.tribISSQN) != "4";

            var regEsp = Vazio(dps.prest?.regTrib?.regEspTrib);
            m.RegimeEspecialTributacao = regEsp == null || regEsp == "0" ? null : Descricao(regEsp, RegimesEspeciaisTributacao);
            m.TipoImunidade = mun?.tpImunidade == null ? null : Descricao(mun.tpImunidade, TiposImunidade);
            m.SuspensaoExigibilidade = mun?.exigSusp?.tpSusp == null ? null : Descricao(mun.exigSusp.tpSusp, TiposSuspensao);
            m.NumeroProcessoSuspensao = Vazio(mun?.exigSusp?.nProcesso);
            m.ExibirRegimeEspecial = m.RegimeEspecialTributacao != null || m.TipoImunidade != null || m.SuspensaoExigibilidade != null || m.NumeroProcessoSuspensao != null;

            m.TipoTributacaoIssqn = mun?.tribISSQN == null ? null : Descricao(mun.tribISSQN, TiposTributacaoIssqn);
            m.RetencaoIssqn = mun?.tpRetISSQN == null ? null : Descricao(mun.tpRetISSQN, TiposRetencaoIssqn);

            if (!String.IsNullOrWhiteSpace(inf.cLocIncid))
                m.MunicipioIncidenciaIssqn = $"{inf.xLocIncid ?? Municipios.Nome(inf.cLocIncid) ?? inf.cLocIncid} / {Municipios.Uf(inf.cLocIncid) ?? "-"} / -";
            else if (!String.IsNullOrWhiteSpace(mun?.cPaisResult))
                m.MunicipioIncidenciaIssqn = $"- / - / {mun.cPaisResult}";

            m.BaseCalculoIssqn = valores?.vBC;
            m.AliquotaIssqn = valores?.pAliqAplic ?? mun?.pAliq;
            m.ValorIssqn = valores?.vISSQN;

            m.BeneficioMunicipal = BeneficioMunicipal(valores?.tpBM, mun?.BM);
            m.CalculoBeneficioMunicipal = valores?.vCalcBM ?? mun?.BM?.vRedBCBM;

            // Total de ajustes (deduções/reduções): vAjusteBCISSQN + vCalcAjusteBCISSQN (NT 008 v1.03.01, item 2.4.5).
            m.TotalDeducoesReducoes = Soma(dps.valores?.vAjusteBC?.vAjusteBCISSQN, valores?.vCalcAjusteBCISSQN);
            if (!m.TotalDeducoesReducoes.HasValue)
            {
                // Leiaute anterior à NT 009, com a fórmula que valia para ele (NT 008 v1.02): vDR ou vCalcDR, mais vCalcReeRepRes.
                var deducoes = dps.valores?.vDedRed?.vDR ?? valores?.vCalcDR;
                var reembolso = inf.IBSCBS?.valores?.vCalcReeRepRes;
                if (deducoes.HasValue || (reembolso ?? 0) > 0) m.TotalDeducoesReducoes = Soma(deducoes, reembolso);
            }

            m.ExibirBeneficioMunicipal = valores?.tpBM != null || mun?.BM != null || m.CalculoBeneficioMunicipal.HasValue
                || m.TotalDeducoesReducoes.HasValue || dps.valores?.vDescCondIncond?.vDescIncond != null;

            var fed = trib?.tribFed;
            var piscofins = fed?.piscofins;
            var tpRet = Vazio(piscofins?.tpRetPisCofins);
            m.Irrf = fed?.vRetIRRF;
            m.ContribuicaoPrevidenciariaRetida = fed?.vRetCP;

            if (tpRet == "1")
            {
                // PIS/COFINS Retido (código antigo): as contribuições retidas somam vRetCSLL, vPis e vCofins,
                // e o PIS e a COFINS de apuração própria saem zerados (NT 008, item 2.4.5).
                m.ContribuicoesSociaisRetidas = Soma(fed?.vRetCSLL, piscofins?.vPis, piscofins?.vCofins);
                m.Pis = 0;
                m.Cofins = 0;
            }
            else
            {
                m.ContribuicoesSociaisRetidas = fed?.vRetCSLL;
                m.Pis = piscofins?.vPis;
                m.Cofins = piscofins?.vCofins;
            }

            if (tpRet != null)
                m.DescricaoContribuicoesSociaisRetidas = TiposRetencaoPisCofins.TryGetValue(tpRet, out String d) ? $"{tpRet} - {d}" : tpRet;

            // Linha impressa só para competências até o fim de 2026 (NT 008, nota 7).
            m.ExibirPisCofins = !m.Competencia.HasValue || m.Competencia.Value.Year <= 2026;
        }

        private static void PreencherIbsCbs(DanfseViewModel m, IbsCbsNFSe ib, IbsCbsDps ibDps)
        {
            // NT 009 (item 2.16): CST e cClassTrib direto no trib; no leiaute anterior, dentro do gIBSCBS.
            var tribIbsCbs = ibDps?.valores?.trib;
            var cst = tribIbsCbs?.CST ?? tribIbsCbs?.gIBSCBS?.CST;
            var cClassTrib = tribIbsCbs?.cClassTrib ?? tribIbsCbs?.gIBSCBS?.cClassTrib;
            if (cst != null || cClassTrib != null) m.CstClassificacaoTributaria = $"{cst ?? "-"} / {cClassTrib ?? "-"}";

            if (ibDps != null || ib != null)
            {
                var cLoc = ib?.cLocalidadeIncid;
                m.IndicadorOperacaoIncidencia = $"{Vazio(ibDps?.cIndOp) ?? "-"} / {Vazio(cLoc) ?? "-"} / {ib?.xLocalidadeIncid ?? Municipios.Nome(cLoc) ?? "-"} / {Municipios.Uf(cLoc) ?? "-"}";
            }

            // Sem o grupo IBS/CBS, as barras de cada campo são mantidas.
            m.CstClassificacaoTributaria = m.CstClassificacaoTributaria ?? "- / -";
            m.IndicadorOperacaoIncidencia = m.IndicadorOperacaoIncidencia ?? "- / - / - / -";
            if (ib == null) return;

            var v = ib.valores;
            m.BaseCalculoIbsCbs = v?.vBC;
            m.ReducaoAliquotaIbsUf = v?.uf?.pRedAliqUF;
            m.ReducaoAliquotaIbsMunicipio = v?.mun?.pRedAliqMun;
            m.ReducaoAliquotaCbs = v?.fed?.pRedAliqCBS;
            m.AliquotaIbsUf = v?.uf?.pIBSUF;
            m.AliquotaIbsMunicipio = v?.mun?.pIBSMun;
            m.AliquotaEfetivaIbsUf = v?.uf?.pAliqEfetUF;
            m.AliquotaEfetivaIbsMunicipio = v?.mun?.pAliqEfetMun;
            m.AliquotaCbs = v?.fed?.pCBS;
            m.AliquotaEfetivaCbs = v?.fed?.pAliqEfetCBS;

            var t = ib.totCIBS;
            m.ValorIbsUf = t?.gIBS?.gIBSUFTot?.vIBSUF;
            m.ValorIbsMunicipio = t?.gIBS?.gIBSMunTot?.vIBSMun;
            m.ValorIbs = t?.gIBS?.vIBSTot;
            m.ValorCbs = t?.gCBS?.vCBS;
            m.ValorLiquidoComIbsCbs = t?.vTotNF;
            m.ReceitaBrutaSimplesNacional = v?.vReceitaBrutaSN;
            m.AliquotaIbsSimplesNacional = t?.gTribSN?.pIBSSN;
            m.ValorIbsSimplesNacional = t?.gTribSN?.vIBSSN;
            m.AliquotaCbsSimplesNacional = t?.gTribSN?.pCBSSN;
            m.ValorCbsSimplesNacional = t?.gTribSN?.vCBSSN;
            m.TotalIbsCbs = m.ValorIbs.HasValue || m.ValorCbs.HasValue ? Math.Round((m.ValorIbs ?? 0) + (m.ValorCbs ?? 0), 2) : (double?)null;
        }

        private static void PreencherTotais(DanfseViewModel m, InfNFSe inf, InfDps dps)
        {
            var valores = dps.valores;
            m.ValorServico = valores?.vServPrest?.vServ;
            m.DescontoIncondicionado = valores?.vDescCondIncond?.vDescIncond;
            m.DescontoCondicionado = valores?.vDescCondIncond?.vDescCond;
            m.TotalRetencoes = inf.valores?.vTotalRet;
            m.ValorLiquido = inf.valores?.vLiq;

            // Sem o grupo IBSCBS na DPS, o valor com IBS/CBS é o próprio valor líquido (NT 008, item 2.4.5).
            if (dps.IBSCBS == null && !m.ValorLiquidoComIbsCbs.HasValue) m.ValorLiquidoComIbsCbs = m.ValorLiquido;

            // Ajustes da base do IBS/CBS: somatório de desconto incondicionado, ajustes calculados (reembolso, repasse ou
            // ressarcimento), ISSQN, PIS, COFINS e ajuste de comércio exterior, impresso sem o sinal (NT 008, item 2.4.5).
            // Na DANFSe Especial entram também os ajustes de locação de imóveis (item 3.4.1).
            // Só os ajustes calculados ficam no grupo IBSCBS; os demais campos existem mesmo quando a nota não traz IBS/CBS,
            // então a soma é feita sempre. Sem nenhum dos campos, fica nulo e imprime "-" (NT 008, nota 14).
            var piscofins = valores?.trib?.tribFed?.piscofins;
            m.ExclusoesReducoesBaseCalculo = Soma(m.DescontoIncondicionado, ReembolsoRepasseRessarcimento(inf.IBSCBS),
                m.Especial ? inf.IBSCBS?.valores?.vCalcAjusteBCLocImoveis : null, inf.valores?.vISSQN,
                piscofins?.vPis, piscofins?.vCofins, valores?.vAjusteBC?.vAjusteBCIBSCBSComExt);
            if (m.ExclusoesReducoesBaseCalculo < 0) m.ExclusoesReducoesBaseCalculo = -m.ExclusoesReducoesBaseCalculo;
            if (!m.ExclusoesReducoesBaseCalculo.HasValue && inf.IBSCBS != null)
                m.ExclusoesReducoesBaseCalculo = 0;
        }

        /// <summary>
        /// Reembolso, repasse ou ressarcimento fora da base do IBS/CBS: vCalcAjusteBCIBSCBS (NT 009, item 2.3) ou vCalcReeRepRes (leiaute anterior).
        /// </summary>
        private static double? ReembolsoRepasseRessarcimento(IbsCbsNFSe ib)
        {
            return ib?.valores?.vCalcAjusteBCIBSCBS ?? ib?.valores?.vCalcReeRepRes;
        }

        private static double? Soma(params double?[] valores)
        {
            return valores.Any(v => v.HasValue) ? Math.Round(valores.Sum(v => v ?? 0), 2) : (double?)null;
        }

        private static String BeneficioMunicipal(String tpBM, BeneficioMunicipalDps bm)
        {
            switch (Vazio(tpBM))
            {
                case null: return null;
                case "1": return "Isenção";
                case "2": return bm?.pRedBCBM.HasValue == true ? $"Redução da BC em {Percentual(bm.pRedBCBM)}" : "Redução da BC";
                case "3": return bm?.vRedBCBM.HasValue == true ? $"Redução da BC em {Moeda(bm.vRedBCBM)}" : "Redução da BC";
                case "4": return "Alíquota diferenciada";
                default: return tpBM.Trim();
            }
        }

        /// <summary>
        /// Informações complementares na ordem e com os rótulos da NT 008 (item 2.4.5), separadas por " | ".
        /// A linha dos totais aproximados dos tributos (Lei 12.741/2012) é obrigatória, fixa e fica por último (nota 12).
        /// </summary>
        private static void PreencherInformacoesComplementares(DanfseViewModel m, InfNFSe inf, InfDps dps)
        {
            var serv = dps.serv;
            var compl = serv?.infoCompl;
            var itensPedido = compl?.gItemPed?.xItemPed?.Select(Vazio).Where(i => i != null).ToList();

            var partes = new List<String>();
            void Adicionar(String rotulo, String valor)
            {
                if (!String.IsNullOrWhiteSpace(valor)) partes.Add($"{rotulo} {valor.Trim()}");
            }

            Adicionar("NFS-e Subst.:", dps.subst?.chSubstda);
            Adicionar("Doc. Ref.:", compl?.docRef);

            // Na DANFSe Especial, os imóveis têm quadro próprio e não há obra, evento nem informações do município (item 3.4.1).
            if (!m.Especial)
            {
                var obra = serv?.obra;
                Adicionar("Inf. Obra - Cód. Obra:", obra?.cObra);
                Adicionar("Inf. Obra - CIB:", obra?.cCIB);
                Adicionar("Inf. Obra - CEP:", Cep(obra?.end?.CEP));
                Adicionar("Inf. Obra - CEP Ext.:", obra?.end?.endExt?.cEndPost);

                // No leiaute anterior à NT 009, os dados da unidade ficam direto no grupo imovel.
                var imovel = dps.IBSCBS?.imovel;
                var unidades = new List<UnidadeImobiliariaDps>(imovel?.gUnidImob ?? new List<UnidadeImobiliariaDps>());
                if (imovel != null) unidades.Add(new UnidadeImobiliariaDps { inscImobFisc = imovel.inscImobFisc, cCIB = imovel.cCIB, end = imovel.end });

                Adicionar("Inf. Imóvel - CIB:", Lista(unidades.Select(u => u.cCIB)));
                Adicionar("Inf. Imóvel - CEP:", Lista(unidades.Select(u => Cep(u.end?.CEP))));
                Adicionar("Insc. Imob.:", Lista(new[] { obra?.inscImobFisc }.Concat(unidades.Select(u => u.inscImobFisc))));
                Adicionar("Cod. Evt.:", serv?.atvEvento?.idAtvEvt);
            }

            Adicionar("Doc. Tec.:", compl?.idDocTec);
            Adicionar("Núm. Ped.:", compl?.xPed);
            Adicionar("Item Ped.:", itensPedido == null ? null : Lista(itensPedido));
            if (!m.Especial) Adicionar("Inf. A. T. Mun.:", inf.xOutInf);

            // Só o texto do contribuinte pode ser abreviado; os demais saem por completo (NT 008, item 2.1.13).
            var demais = String.Join(" | ", partes);
            var contribuinte = Espacos(compl?.xInfComp);
            if (contribuinte != null)
            {
                const String rotulo = "Inf. Cont.: ";
                int livre = 1997 - rotulo.Length - (demais.Length > 0 ? demais.Length + 3 : 0);
                contribuinte = Limitar(contribuinte, Math.Max(0, livre));
                m.InformacoesContribuinte = contribuinte;
                demais = rotulo + contribuinte + (demais.Length > 0 ? " | " + demais : "");
            }

            // Como na DANFSe do site, a primeira linha é das informações do contribuinte; sem elas, fica em branco.
            m.InformacoesComplementares = demais + "\n" + TotaisAproximados(dps.valores?.trib?.totTrib);
        }

        internal const String RotuloTotaisAproximados = "Totais Aproximados dos Tributos cfe. Lei nº 12.741/2012:";
        internal const String RotuloAliquotaSimplesNacional = "Alíquota no Simples Nacional:";

        /// <summary>
        /// Totais aproximados em reais ou em percentual, ou a alíquota no Simples Nacional. Sem valores no XML, saem com traço
        /// (NT 008, notas 12 e 14).
        /// </summary>
        private static String TotaisAproximados(TotalTributosDps tot)
        {
            if (tot?.pTotTribSN != null) return $"{RotuloAliquotaSimplesNacional} {Percentual(tot.pTotTribSN)}";

            var p = tot?.pTotTrib;
            var v = tot?.vTotTrib;
            return p != null
                ? $"{RotuloTotaisAproximados} Federais: {Percentual(p.pTotTribFed)}; Estaduais: {Percentual(p.pTotTribEst)}; Municipais: {Percentual(p.pTotTribMun)}"
                : $"{RotuloTotaisAproximados} Federais: {Moeda(v?.vTotTribFed)}; Estaduais: {Moeda(v?.vTotTribEst)}; Municipais: {Moeda(v?.vTotTribMun)}";
        }

        private static String Lista(IEnumerable<String> valores)
        {
            var validos = valores.Select(Vazio).Where(v => v != null).Distinct().ToArray();
            return validos.Length == 0 ? null : String.Join(", ", validos);
        }

        /// <summary>
        /// Limita o texto ao número de caracteres sugerido pela NT 008, terminando com reticências.
        /// </summary>
        internal static String Limitar(String texto, int maximo)
        {
            if (texto == null || texto.Length <= maximo) return texto;
            return texto.Substring(0, maximo).TrimEnd() + "...";
        }

        #endregion

        #region Tabelas de códigos

        // Domínios do leiaute da NFS-e Nacional (Anexo VI, v1.04.01) e descrições da NT 008 (DANFSe).
        // Quando o texto da DANFSe do site da NFS-e difere do leiaute, vale o do site (ex.: "Não optante").

        private static readonly Dictionary<String, String> TiposEmitente = new Dictionary<String, String>
        {
            { "1", "Prestador" }, { "2", "Tomador" }, { "3", "Intermediário" },
        };

        private static readonly Dictionary<String, String> Situacoes = new Dictionary<String, String>
        {
            { "100", "NFS-e Gerada" },
            { "102", "NFS-e de Decisão Judicial ou Administrativa" },
            { "103", "NFS-e Avulsa" },
            { "107", "NFS-e MEI" },
        };

        private static readonly Dictionary<String, String> Finalidades = new Dictionary<String, String>
        {
            { "0", "NFS-e regular" }, { "1", "NFS-e de crédito" }, { "2", "NFS-e de débito" },
        };

        private static readonly Dictionary<String, String> OpcoesSimplesNacional = new Dictionary<String, String>
        {
            { "1", "Não optante" },
            { "2", "Optante - Microempreendedor Individual (MEI)" },
            { "3", "Optante - Microempresa ou Empresa de Pequeno Porte (ME/EPP)" },
            { "4", "Optante Pendente" },
        };

        private static readonly Dictionary<String, String> RegimesApuracaoSimplesNacional = new Dictionary<String, String>
        {
            { "1", "Regime de apuração dos tributos federais e municipal pelo SN" },
            { "2", "Regime de apuração dos tributos federais pelo SN e o ISSQN pela NFS-e conforme respectiva legislação municipal do tributo" },
            { "3", "Regime de apuração dos tributos federais e municipal pela NFS-e conforme respectivas legislações federal e municipal de cada tributo" },
        };

        private static readonly Dictionary<String, String> RegimesApuracaoIbsCbsSimplesNacional = new Dictionary<String, String>
        {
            { "1", "IBS e CBS apurados pelo SN" },
            { "2", "CBS apurada pelo SN e IBS apurado pelo regime regular" },
            { "3", "IBS e CBS apurados pelo regime regular" },
        };

        // NT 009, item 2.4. A NT 008 cita o código 99, que não consta desse domínio: sem descrição oficial, sai só o código.
        private static readonly Dictionary<String, String> AtividadesSimplesNacional = new Dictionary<String, String>
        {
            { "7", "Prestação de serviços, cessão de direitos, de uso ou de espaço com incidência do ISS, tributados exclusivamente pelo Anexo III" },
            { "8", "Prestação de serviços contábeis autorizados a pagar o ISS em valor fixo em guia do Município - Anexo III" },
            { "9", "Prestação de serviços - Sujeitos ao Fator \"R\" – Anexo III ou V" },
            { "10", "Prestação de serviços de transporte municipal rodoviário, metroviário, ferroviário e aquaviário de passageiros relacionados no subitem 16.01 da lista anexa à LC 116/2003 - Anexo III" },
            { "11", "Locação de bens móveis e operações com serviços, bens imateriais e direitos, inclusive com bens imóveis, sem incidência de ISS - Anexo III" },
            { "12", "Prestação de serviços da área da construção civil relacionados nos subitens 7.02 e 7.05 da lista anexa à LC 116/2003 - Anexo III" },
            { "13", "Prestação de serviços da área da construção civil relacionados nos subitens 7.02 e 7.05 da lista anexa à LC 116/2003 - Anexo IV" },
            { "14", "Prestação de serviços - Anexo IV" },
            { "90", "Operações não tributadas" },
        };

        private static readonly Dictionary<String, String> TiposCobrancaCondominio = new Dictionary<String, String>
        {
            { "01", "Condomínio Ordinário" },
            { "02", "Condomínio Privativo" },
            { "03", "Fundo de Promoção e Propaganda (FPP)" },
            { "04", "Impostos e Taxas" },
            { "05", "Fundo de Reserva" },
            { "99", "Outra Cobrança" },
        };

        private static readonly Dictionary<String, String> TiposDescontoCondominio = new Dictionary<String, String>
        {
            { "1", "Desconto Incondicionado" }, { "2", "Desconto Condicionado" },
        };

        private static readonly Dictionary<String, String> RegimesEspeciaisTributacao = new Dictionary<String, String>
        {
            { "0", "Nenhum" },
            { "1", "Ato Cooperado (Cooperativa)" },
            { "2", "Estimativa" },
            { "3", "Microempresa Municipal" },
            { "4", "Notário ou Registrador" },
            { "5", "Profissional Autônomo" },
            { "6", "Sociedade de Profissionais" },
            { "9", "Outros" },
        };

        private static readonly Dictionary<String, String> TiposTributacaoIssqn = new Dictionary<String, String>
        {
            { "1", "Operação Tributável" }, { "2", "Imunidade" }, { "3", "Exportação de Serviço" }, { "4", "Não Incidência" },
        };

        private static readonly Dictionary<String, String> TiposImunidade = new Dictionary<String, String>
        {
            { "0", "Imunidade (tipo não informado na nota de origem)" },
            { "1", "Patrimônio, renda ou serviços, uns dos outros (CF88, Art 150, VI, a)" },
            { "2", "Entidades religiosas e templos de qualquer culto, inclusive suas organizações assistenciais e beneficentes (CF88, Art 150, VI, b)" },
            { "3", "Patrimônio, renda ou serviços dos partidos políticos, inclusive suas fundações, das entidades sindicais dos trabalhadores, das instituições de educação e de assistência social, sem fins lucrativos, atendidos os requisitos da lei (CF88, Art 150, VI, c)" },
            { "4", "Livros, jornais, periódicos e o papel destinado a sua impressão (CF88, Art 150, VI, d)" },
            { "5", "Fonogramas e videofonogramas musicais produzidos no Brasil contendo obras musicais ou literomusicais de autores brasileiros e/ou obras em geral interpretadas por artistas brasileiros bem como os suportes materiais ou arquivos digitais que os contenham, salvo na etapa de replicação industrial de mídias ópticas de leitura a laser (CF88, Art 150, VI, e)" },
        };

        private static readonly Dictionary<String, String> TiposSuspensao = new Dictionary<String, String>
        {
            { "1", "Exigibilidade Suspensa por Decisão Judicial" },
            { "2", "Exigibilidade Suspensa por Processo Administrativo" },
        };

        private static readonly Dictionary<String, String> TiposRetencaoIssqn = new Dictionary<String, String>
        {
            { "1", "Não Retido" }, { "2", "Retido pelo Tomador" }, { "3", "Retido pelo Intermediário" },
        };

        // Os códigos 1 e 2 são do leiaute anterior e deixam de ser aceitos quando os grupos IBSCBS se tornam obrigatórios.
        private static readonly Dictionary<String, String> TiposRetencaoPisCofins = new Dictionary<String, String>
        {
            { "0", "PIS/COFINS/CSLL Não Retidos" },
            { "1", "PIS/COFINS Retido" },
            { "2", "PIS/COFINS Não Retido" },
            { "3", "PIS/COFINS/CSLL Retidos" },
            { "4", "PIS/COFINS Retidos, CSLL Não Retido" },
            { "5", "PIS Retido, COFINS/CSLL Não Retido" },
            { "6", "COFINS Retido, PIS/CSLL Não Retido" },
            { "7", "PIS Não Retido, COFINS/CSLL Retidos" },
            { "8", "PIS/COFINS Não Retidos, CSLL Retido" },
            { "9", "COFINS Não Retido, PIS/CSLL Retidos" },
        };

        private static String Descricao(String codigo, Dictionary<String, String> tabela)
        {
            if (String.IsNullOrWhiteSpace(codigo)) return null;
            return tabela.TryGetValue(codigo.Trim(), out String d) ? d : codigo.Trim();
        }

        #endregion

        #region Formatação

        internal static String Moeda(double? valor) => valor.HasValue ? "R$ " + valor.Value.ToString("#,0.00", Formatador.Cultura) : "-";

        internal static String Percentual(double? valor) => valor.HasValue ? valor.Value.ToString("0.00", Formatador.Cultura) + " %" : "-";

        private static DateTime? Data(String data)
        {
            return DateTime.TryParseExact(data, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? d : (DateTime?)null;
        }

        private static String Vazio(String s) => String.IsNullOrWhiteSpace(s) ? null : s.Trim();

        /// <summary>
        /// Junta espaços repetidos em um só, como a DANFSe do site faz nos textos livres.
        /// </summary>
        private static String Espacos(String s) => Vazio(s) == null ? null : System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"\s+", " ");

        private static String EspacosPreservandoLinhas(String s)
        {
            if (Vazio(s) == null) return null;

            var linhas = s.Replace("\r", "")
                .Split('\n')
                .Select(l => System.Text.RegularExpressions.Regex.Replace(l.Trim(), @"[ \t]+", " "))
                .Where(l => l.Length > 0);

            return String.Join("\n", linhas);
        }

        private static String Juntar(String separador, params String[] partes)
        {
            var validas = partes.Where(p => !String.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).ToArray();
            return validas.Length == 0 ? null : String.Join(separador, validas);
        }

        /// <summary>
        /// Código do município sem pontuação, como na NT 008 (nnnnnnn): 3304557.
        /// </summary>
        private static String CodigoIbge(String c) => Vazio(c);

        /// <summary>
        /// Código NCM: 84713000 → 8471.30.00.
        /// </summary>
        private static String Ncm(String c)
        {
            c = Vazio(c);
            return c != null && c.Length == 8 ? $"{c.Substring(0, 4)}.{c.Substring(4, 2)}.{c.Substring(6)}" : c;
        }

        /// <summary>
        /// CEP como na DANFSe oficial: 20080002 → 20.080-002.
        /// </summary>
        private static String Cep(String c)
        {
            c = Vazio(c);
            return c != null && c.Length == 8 ? $"{c.Substring(0, 2)}.{c.Substring(2, 3)}-{c.Substring(5)}" : c;
        }

        /// <summary>
        /// Código de tributação nacional: 030403 → 03.04.03.
        /// </summary>
        private static String CodigoTributacaoNacional(String c)
        {
            c = Vazio(c);
            return c != null && c.Length == 6 ? $"{c.Substring(0, 2)}.{c.Substring(2, 2)}.{c.Substring(4)}" : c;
        }

        /// <summary>
        /// Código da NBS: 110011210 → 1.1001.12.10.
        /// </summary>
        private static String CodigoNbs(String c)
        {
            c = Vazio(c);
            return c != null && c.Length == 9 ? $"{c.Substring(0, 1)}.{c.Substring(1, 4)}.{c.Substring(5, 2)}.{c.Substring(7)}" : c;
        }

        #endregion
    }
}
