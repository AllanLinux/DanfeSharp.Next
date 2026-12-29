using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using DanfeSharp.Next.Esquemas.NFe;

namespace DanfeSharp.Next.Modelo
{
    public static class DanfeViewModelCreator
    {
        public readonly static IEnumerable<FormaEmissao> FormasEmissaoSuportadas = new FormaEmissao[]
        {
            FormaEmissao.Normal, FormaEmissao.ContingenciaFS, FormaEmissao.ContingenciaSCAN, FormaEmissao.ContingenciaDPEC,
            FormaEmissao.ContingenciaFSDA, FormaEmissao.ContingenciaSVCAN, FormaEmissao.ContingenciaSVCRS
        };

        /// <summary>
        /// Formas de emissão em que o DANFE é impresso antes da autorização de uso, sem o protNFe
        /// (MOC 7.0 Anexo II, itens 3.9.2 e 3.9.3).
        /// </summary>
        private static readonly FormaEmissao[] FormasEmissaoSemProtocolo = { FormaEmissao.ContingenciaFS, FormaEmissao.ContingenciaFSDA, FormaEmissao.ContingenciaDPEC };

        /// <summary>
        /// Monta os 36 dígitos do código de barras adicional "Dados da NF-e" (MOC 7.0 Anexo II, item 3.9.2):
        /// cUF (2), tpEmis (1), CNPJ/CPF (14), vNF (14), ICMSp (1), ICMSs (1), DD (2) e DV (1).
        /// </summary>
        internal static String MontarDadosNFeContingencia(InfNFe infNfe, String chaveAcesso)
        {
            var dest = infNfe.dest;
            var ender = dest?.Endereco;
            bool exterior = ender != null && (ender.UF == "EX" || (ender.cMun ?? "").StartsWith("99"));

            // UF do destinatário ou remetente pelos dois primeiros dígitos do código do município (IBGE); 99 no exterior.
            String cUF = exterior ? "99"
                : ender?.cMun?.Length >= 2 && Char.IsDigit(ender.cMun[0]) && Char.IsDigit(ender.cMun[1]) ? ender.cMun.Substring(0, 2)
                : chaveAcesso.Substring(0, 2);

            // CPF só tem dígitos; o CNPJ pode ter letras (CNPJ alfanumérico, NT Conjunta 2025.001), e o DV usa o valor
            // ASCII - 48 de cada caractere.
            String doc;
            if (exterior) doc = "";
            else if (!String.IsNullOrWhiteSpace(dest?.CNPJ))
                doc = new String(dest.CNPJ.ToUpperInvariant().Where(c => (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z')).ToArray());
            else
                doc = new String((dest?.CPF ?? "").Where(c => c >= '0' && c <= '9').ToArray());
            if (doc.Length > 14) doc = doc.Substring(doc.Length - 14);
            var tot = infNfe.total.ICMSTot;
            long vNF = (long)Math.Round(tot.vNF * 100, MidpointRounding.AwayFromZero);

            var ide = infNfe.ide;
            int dia = ide.dhEmi.HasValue ? ide.dhEmi.Value.DateTimeOffsetValue.Day : ide.dEmi?.Day ?? 0;

            var sb = new StringBuilder()
                .Append(cUF.PadLeft(2, '0'))
                .Append((int)ide.tpEmis)
                .Append(doc.PadLeft(14, '0'))
                .Append(vNF.ToString().PadLeft(14, '0'))
                .Append(tot.vICMS > 0 ? '1' : '2')
                .Append(tot.vST > 0 ? '1' : '2')
                .Append(dia.ToString("00"));

            return sb.Append(CalcularDigitoModulo11(sb.ToString())).ToString();
        }

        /// <summary>
        /// Dígito verificador calculado como o da chave de acesso: módulo 11 com pesos de 2 a 9 da direita para a esquerda.
        /// </summary>
        internal static int CalcularDigitoModulo11(String numero)
        {
            int soma = 0, peso = 2;
            for (int i = numero.Length - 1; i >= 0; i--)
            {
                soma += (numero[i] - '0') * peso;
                peso = peso == 9 ? 2 : peso + 1;
            }

            int resto = soma % 11;
            return resto == 0 || resto == 1 ? 0 : 11 - resto;
        }

        /// <summary>
        /// Lê o XML do evento EPEC (procEventoNFe, tpEvento 110140) e consigna no modelo o número, a data e a hora do
        /// protocolo de autorização do EPEC (MOC 7.0 Anexo II, item 3.9.3).
        /// </summary>
        public static void DefinirProtocoloEpec(DanfeViewModel model, String xmlEvento)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            if (xmlEvento == null) throw new ArgumentNullException(nameof(xmlEvento));

            DanfeSharp.Next.Eventos.ProcEventoNFe proc;
            using (var reader = new StringReader(xmlEvento))
                proc = (DanfeSharp.Next.Eventos.ProcEventoNFe)new XmlSerializer(typeof(DanfeSharp.Next.Eventos.ProcEventoNFe)).Deserialize(reader);

            var inf = proc?.evento?.infEvento;
            var ret = proc?.retEvento?.infEvento;

            if (inf?.tpEvento != "110140")
                throw new ArgumentException("O XML não é de um evento EPEC (tpEvento 110140).", nameof(xmlEvento));

            if (!String.IsNullOrWhiteSpace(model.ChaveAcesso) && inf.chNFe != model.ChaveAcesso)
                throw new ArgumentException("O evento EPEC é de outra NF-e (chNFe diferente da chave de acesso).", nameof(xmlEvento));

            if (String.IsNullOrWhiteSpace(ret?.nProt))
                throw new ArgumentException("O evento EPEC não possui o protocolo de autorização (retEvento/nProt).", nameof(xmlEvento));

            model.ProtocoloEpec = $"{ret.nProt} {ret.dhRegEvento?.DateTimeOffsetValue.DateTime.ToString("dd/MM/yyyy HH:mm:ss")}".Trim();
        }

        internal static EmpresaViewModel CreateEmpresaFrom(Empresa empresa)
        {
            EmpresaViewModel model = new EmpresaViewModel();

            model.RazaoSocial = empresa.xNome;
            model.CnpjCpf = !String.IsNullOrWhiteSpace(empresa.CNPJ) ? empresa.CNPJ : empresa.CPF;
            model.Ie = empresa.IE;
            model.IeSt = empresa.IEST;
            model.Email = empresa.email;

            var end = empresa.Endereco;

            if (end != null)
            {
                model.EnderecoLogadrouro = end.xLgr;
                model.EnderecoNumero = end.nro;
                model.EnderecoBairro = end.xBairro;
                model.Municipio = end.xMun;
                model.EnderecoUf = end.UF;
                model.EnderecoCep = end.CEP;
                model.Telefone = end.fone;
                model.EnderecoComplemento = end.xCpl;
            }

            if (empresa is Emitente)
            {
                var emit = empresa as Emitente;
                model.IM = emit.IM;
                model.CRT = emit.CRT;
                model.NomeFantasia = emit.xFant;
            }

            return model;
        }

        internal static DanfeViewModel CreateFromXmlString(String xml)
        {
            ProcNFe nfe = null;
            XmlSerializer serializer = new XmlSerializer(typeof(ProcNFe));

            try
            {
                using (TextReader reader = new StringReader(xml))
                {
                    nfe = (ProcNFe)serializer.Deserialize(reader);
                }

                return CreateFromXml(nfe);
            }
            catch (System.InvalidOperationException e)
            {
                throw new Exception("Não foi possível interpretar o texto Xml.", e);
            }
        }

        /// <summary>
        /// Cria o modelo a partir de um arquivo xml.
        /// </summary>
        /// <param name="caminho"></param>
        /// <returns></returns>
        public static DanfeViewModel CriarDeArquivoXml(String caminho)
        {
            using (StreamReader sr = new StreamReader(caminho, true))
            {
                return CriarDeArquivoXmlInternal(sr);
            }
        }

        /// <summary>
        /// Cria o modelo a partir de um arquivo xml contido num stream.
        /// </summary>
        /// <param name="stream"></param>
        /// <returns>Modelo</returns>
        public static DanfeViewModel CriarDeArquivoXml(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));     

            using (StreamReader sr = new StreamReader(stream, true))
            {
                return CriarDeArquivoXmlInternal(sr);
            }
        }

        /// <summary>
        /// Cria o modelo a partir de uma string xml.
        /// </summary>
        public static DanfeViewModel CriarDeStringXml(string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));

            using (StringReader sr = new StringReader(str))
            {
                return CriarDeArquivoXmlInternal(sr);
            }
        }


        private static DanfeViewModel CriarDeArquivoXmlInternal(TextReader reader)
        {
            ProcNFe nfe = null;
            XmlSerializer serializer = new XmlSerializer(typeof(ProcNFe));

            try
            {
                nfe = (ProcNFe)serializer.Deserialize(reader);
                return CreateFromXml(nfe);
            }
            catch (System.InvalidOperationException e)
            {
                if (e.InnerException is XmlException)
                {
                    XmlException ex = (XmlException)e.InnerException;
                    throw new Exception(String.Format("Não foi possível interpretar o Xml. Linha {0} Posição {1}.", ex.LineNumber, ex.LinePosition));
                }

                throw new XmlException("O Xml não parece ser uma NF-e processada.", e);
            }
        }

        internal static void ExtrairDatas(DanfeViewModel model, InfNFe infNfe)
        {
            var ide = infNfe.ide;

            if (infNfe.Versao.Maior >= 3)
            {
                if(ide.dhEmi.HasValue) model.DataHoraEmissao = ide.dhEmi?.DateTimeOffsetValue.DateTime;
                if(ide.dhSaiEnt.HasValue) model.DataSaidaEntrada = ide.dhSaiEnt?.DateTimeOffsetValue.DateTime;

                if (model.DataSaidaEntrada.HasValue)
                {
                    model.HoraSaidaEntrada = model.DataSaidaEntrada?.TimeOfDay;
                }
            }
            else
            {
                model.DataHoraEmissao = ide.dEmi;
                model.DataSaidaEntrada = ide.dSaiEnt;

                if (!String.IsNullOrWhiteSpace(ide.hSaiEnt))
                {
                    model.HoraSaidaEntrada = TimeSpan.Parse(ide.hSaiEnt);
                }

            }
        }

        internal static CalculoImpostoViewModel CriarCalculoImpostoViewModel(ICMSTotal i)
        {
            if (i == null)
                throw new ArgumentException("A nota não possui o grupo total/ICMSTot, obrigatório no leiaute da NF-e e da NFC-e.", nameof(i));

            return new CalculoImpostoViewModel()
            {
                ValorAproximadoTributos = i.vTotTrib,
                BaseCalculoIcms = i.vBC,
                ValorIcms = i.vICMS,
                BaseCalculoIcmsSt = i.vBCST,
                ValorIcmsSt = i.vST,
                ValorTotalProdutos = i.vProd,
                ValorFrete = i.vFrete,
                ValorSeguro = i.vSeg,
                Desconto = i.vDesc,
                ValorII = i.vII,
                ValorIpi = i.vIPI,
                ValorPis = i.vPIS,
                ValorCofins = i.vCOFINS,
                OutrasDespesas = i.vOutro,
                ValorTotalNota = i.vNF,
                ValorTotalProdutosFinal = i.vProdFinalTot,
                ValorFreteFinal = i.vFreteFinalTot,
                ValorSeguroFinal = i.vSegFinalTot,
                DescontoFinal = i.vDescFinalTot,
                OutrasDespesasFinal = i.vOutroFinalTot,
                vFCPUFDest = i.vFCPUFDest,
                vICMSUFDest = i.vICMSUFDest,
                vICMSUFRemet = i.vICMSUFRemet,
                ValorFcp = i.vFCP,
                ValorFcpSt = i.vFCPST,
                QuantidadeBaseIcmsMonofasico = i.qBCMono,
                ValorIcmsMonofasico = i.vICMSMono,
                QuantidadeBaseIcmsMonofasicoRetencao = i.qBCMonoReten,
                ValorIcmsMonofasicoRetencao = i.vICMSMonoReten
            };
        }

        /// <summary>
        /// Extrai os totais do IBS, CBS e IS (NT 2025.002-RTC).
        /// </summary>
        internal static void ExtrairTotaisReformaTributaria(CalculoImpostoViewModel m, Total total)
        {
            m.ValorImpostoSeletivo = total.ISTot?.vIS;
            m.ValorTotalNotaComIbsCbsIs = total.vNFTot;

            var t = total.IBSCBSTot;
            if (t == null) return;

            m.BaseCalculoIbsCbs = t.vBCIBSCBS;
            m.ValorIbs = t.gIBS?.vIBS;
            m.ValorIbsUf = t.gIBS?.gIBSUF?.vIBSUF;
            m.ValorIbsMunicipio = t.gIBS?.gIBSMun?.vIBSMun;
            m.ValorCbs = t.gCBS?.vCBS;

            var mono = t.gMono;

            if (mono != null)
            {
                m.ValorIbsMonofasico = mono.vIBSMono;
                m.ValorCbsMonofasica = mono.vCBSMono;
                m.ValorIbsMonofasicoRetencao = mono.vIBSMonoReten;
                m.ValorCbsMonofasicaRetencao = mono.vCBSMonoReten;
            }
        }

        /// <summary>
        /// Cria o modelo de um item da NF-e ou da NFC-e.
        /// </summary>
        internal static ProdutoViewModel CriarProduto(Detalhe det)
        {
            ProdutoViewModel produto = new ProdutoViewModel();
            produto.Codigo = det.prod.cProd;
            produto.Descricao = det.prod.xProd;
            produto.Ncm = det.prod.NCM;
            produto.Cfop = det.prod.CFOP;
            produto.Unidade = det.prod.uCom;
            produto.Quantidade = det.prod.qCom;
            produto.ValorUnitario = det.prod.vUnCom;
            produto.ValorTotal = det.prod.vProd;
            produto.ValorUnitarioFinal = det.prod.vUnComFinal;
            produto.ValorTotalFinal = det.prod.vProdFinal;
            produto.InformacoesAdicionais = det.infAdProd;

            if (Double.TryParse(det.prod.vDesc, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double vDesc))
                produto.ValorDesconto = vDesc;

            var imposto = det.imposto;

            produto.PossuiIcms = imposto?.ICMS?.ICMS != null;

            if (imposto != null)
            {
                if (imposto.ICMS != null)
                {
                    var icms = imposto.ICMS.ICMS;

                    if (icms != null)
                    {
                        produto.ValorIcms = icms.vICMS;
                        produto.BaseIcms = icms.vBC;
                        produto.AliquotaIcms = icms.pICMS;
                        produto.BaseIcmsSt = icms.vBCST;
                        produto.ValorIcmsSt = icms.vICMSST;
                        produto.OCst = icms.orig + " " + icms.CST + icms.CSOSN;
                    }
                }

                if (imposto.IPI != null)
                {
                    var ipi = imposto.IPI.IPITrib;

                    if (ipi != null)
                    {
                        produto.ValorIpi = ipi.vIPI;
                        produto.AliquotaIpi = ipi.pIPI;
                        produto.BaseIpi = ipi.vBC;
                    }
                }

                if (imposto.IBSCBS != null)
                {
                    var ibsCbs = imposto.IBSCBS;
                    produto.CstIbsCbs = ibsCbs.CST;
                    produto.ClassificacaoTributaria = ibsCbs.cClassTrib;

                    var g = ibsCbs.gIBSCBS;

                    if (g != null)
                    {
                        produto.BaseIbsCbs = g.vBC;
                        produto.AliquotaIbsUf = g.gIBSUF?.AliquotaDanfe;
                        produto.ValorIbsUf = g.gIBSUF?.vIBSUF;
                        produto.AliquotaIbsMunicipio = g.gIBSMun?.AliquotaDanfe;
                        produto.ValorIbsMunicipio = g.gIBSMun?.vIBSMun;
                        produto.AliquotaCbs = g.gCBS?.AliquotaDanfe;
                        produto.ValorCbs = g.gCBS?.vCBS;
                    }

                    ExtrairMonofasia(produto.TributosMonofasicos, ibsCbs.gIBSCBSMono);
                }

                if (imposto.IS != null)
                {
                    var valoresIs = imposto.IS.Valores;
                    produto.BaseIs = valoresIs.vBCIS;
                    produto.AliquotaIs = valoresIs.pIS;
                    produto.AliquotaEspecificaIs = valoresIs.adRemIS;
                    produto.UnidadeTributavelIs = valoresIs.uTrib;
                    produto.QuantidadeTributavelIs = valoresIs.qTrib;
                    produto.ValorIs = valoresIs.vIS;
                }
            }

            return produto;
        }

        /// <summary>
        /// Extrai as parcelas monofásicas do IBS e da CBS do item (NT 2026.010 item 4.4). Parcelas zeradas, enviadas por
        /// padrão por alguns emissores, não se aplicam à operação e são ignoradas.
        /// </summary>
        private static void ExtrairMonofasia(List<TributoMonofasicoViewModel> tributos, GrupoIBSCBSMono mono)
        {
            if (mono == null) return;

            void Adicionar(String tributo, String parcela, double? baseCalculo, double? aliquota, double? valor, bool adRem)
            {
                if (!(baseCalculo > 0) && !(valor > 0)) return;
                tributos.Add(new TributoMonofasicoViewModel { Tributo = tributo, Parcela = parcela, BaseCalculo = baseCalculo, Aliquota = aliquota, Valor = valor, AdRem = adRem });
            }

            void AdRem(GrupoMonofasia g, bool ibs)
            {
                if (g == null) return;
                String t = ibs ? "IBS" : "CBS";
                var p = g.gMonoPadrao;
                var r = g.gMonoReten;
                var a = g.gMonoRet;
                var d = g.gpBioDiferenca;
                if (p != null) Adicionar(t, "MONO", p.qBCMono, ibs ? p.adRemIBS : p.adRemCBS, ibs ? p.vIBSMono : p.vCBSMono, true);
                if (r != null) Adicionar(t, "MONO RETEN", r.qBCMonoReten, ibs ? r.adRemIBSReten : r.adRemCBSReten, ibs ? r.vIBSMonoReten : r.vCBSMonoReten, true);
                if (a != null) Adicionar(t, "MONO RET ANT", a.qBCMonoRet, ibs ? a.adRemIBSRet : a.adRemCBSRet, ibs ? a.vIBSMonoRet : a.vCBSMonoRet, true);
                if (d != null) Adicionar(t, "DIF BIO", d.qBCBioComb, null, ibs ? d.vIBSDiferenca : d.vCBSDiferenca, true);
            }

            void AdValorem(GrupoMonofasia g, bool ibs)
            {
                if (g == null) return;
                String t = ibs ? "IBS" : "CBS";
                var p = g.gMonoPadrao;
                var r = g.gMonoReten;
                var a = g.gMonoRet;
                var d = g.gpBioDiferenca;
                if (p != null && ibs)
                {
                    Adicionar("IBS UF", "MONO", p.vBCMono, p.pAliqMonoUF, p.vIBSMonoUF, false);
                    Adicionar("IBS MUN", "MONO", p.vBCMono, p.pAliqMonoMun, p.vIBSMonoMun, false);
                }
                else if (p != null) Adicionar(t, "MONO", p.vBCMono, p.pAliqMonoCBS, p.vCBSMono, false);
                if (r != null) Adicionar(t, "MONO RETEN", r.vBCMonoReten, r.pAliqMonoReten, ibs ? r.vIBSMonoReten : r.vCBSMonoReten, false);
                if (a != null) Adicionar(t, "MONO RET ANT", null, null, ibs ? a.vIBSMonoRet : a.vCBSMonoRet, false);
                // A diferença de mistura é sempre em quantidade de biocombustível (UB94a e UB104a).
                if (d != null) Adicionar(t, "DIF BIO", d.qBCBioComb, null, ibs ? d.vIBSDiferenca : d.vCBSDiferenca, true);
            }

            // Leiaute anterior à NT 2025.002 v1.50: IBS e CBS no mesmo grupo, sempre ad rem.
            AdRem(mono, true);
            AdRem(mono, false);

            AdRem(mono.gIBSMonoAdRem, true);
            AdValorem(mono.gIBSMonoAdValorem, true);
            AdRem(mono.gCBSMonoAdRem, false);
            AdValorem(mono.gCBSMonoAdValorem, false);
        }

        public static DanfeViewModel CreateFromXml(ProcNFe procNfe)
        {
            DanfeViewModel model = new DanfeViewModel();

            var nfe = procNfe?.NFe;
            var infNfe = nfe?.infNFe
                ?? throw new ArgumentException("A NF-e não possui o grupo infNFe no namespace http://www.portalfiscal.inf.br/nfe.", nameof(procNfe));
            var ide = infNfe.ide;
            model.TipoEmissao = ide.tpEmis;

            if (ide.mod != 55)
            {
                throw new NotSupportedException("O DANFE é gerado apenas para a NF-e (mod 55). Para a NFC-e (mod 65), use DanfeSharp.Next.NFCe.Danfce.");
            }

            if(!FormasEmissaoSuportadas.Contains(model.TipoEmissao))
            {
                throw new NotSupportedException($"O tpEmis {ide.tpEmis} não é suportado.");
            }

            model.Orientacao = ide.tpImp == 1 ? Orientacao.Retrato : Orientacao.Paisagem;

            // NT 2026.010 item 4.5: QR Code do grupo ZX, exibido no DANFE quando informado no XML.
            model.QrCode = String.IsNullOrWhiteSpace(nfe.infNFeSupl?.qrCode) ? null : nfe.infNFeSupl.qrCode.Trim();

            // MOC 7.0 Anexo II, item 3.9.1: na emissão normal e em contingência SVC, o DANFE é impresso após a
            // autorização de uso, com o protocolo no campo 2. Em FS, FS-DA (3.9.2) e EPEC (3.9.3) ele é impresso antes.
            var infProt = procNfe.protNFe?.infProt;
            if (infProt == null && !FormasEmissaoSemProtocolo.Contains(model.TipoEmissao))
                throw new ArgumentException("A NF-e não possui o protocolo de autorização de uso (protNFe). O DANFE só pode ser impresso após a autorização de uso (MOC 7.0, Anexo II, item 3.9.1).", nameof(procNfe));

            if (infProt != null)
            {
                model.CodigoStatusReposta = infProt.cStat;
                model.DescricaoStatusReposta = infProt.xMotivo;
            }

            model.TipoAmbiente = (int)ide.tpAmb;
            model.NfNumero = ide.nNF;
            model.NfSerie = ide.serie;
            model.NaturezaOperacao = ide.natOp;
            // Id = "NFe" + chave de acesso (44 caracteres). Aceita também a chave sem o prefixo. Formato da chave:
            // 6 dígitos (cUF, AAMM), CNPJ/CPF com letras maiúsculas permitidas e 26 dígitos (NT Conjunta 2025.001).
            var id = procNfe.NFe.infNFe.Id?.Trim() ?? "";
            var chave = id.StartsWith("NFe", StringComparison.Ordinal) ? id.Substring(3) : id;
            if (System.Text.RegularExpressions.Regex.IsMatch(chave, "^[0-9]{6}[0-9A-Z]{12}[0-9]{26}$")) model.ChaveAcesso = chave;
            else throw new ArgumentException($"O atributo Id do infNFe deve ter \"NFe\" seguido dos 44 caracteres da chave de acesso (informado: \"{id}\").", nameof(procNfe));
            model.TipoNF = (int)ide.tpNF;

            model.Emitente = CreateEmpresaFrom(infNfe.emit);
            model.Destinatario = CreateEmpresaFrom(infNfe.dest);

            // Local retirada e entrega 
            if (infNfe.retirada != null)
            {
                model.LocalRetirada = CreateLocalRetiradaEntrega(infNfe.retirada);
            }

            if (infNfe.entrega != null)
            {
                model.LocalEntrega = CreateLocalRetiradaEntrega(infNfe.entrega);
            }

            model.NotasFiscaisReferenciadas = ide.NFref.Select(x => x.ToString()).ToList();

            // Informações adicionais de compra
            if (infNfe.compra != null)
            {
                model.Contrato = infNfe.compra.xCont;
                model.NotaEmpenho = infNfe.compra.xNEmp;
                model.Pedido = infNfe.compra.xPed;
            }

            foreach (var det in infNfe.det)
            {
                model.Produtos.Add(CriarProduto(det));
            }

            if (infNfe.cobr != null)
            {
                foreach (var item in infNfe.cobr.dup)
                {
                    DuplicataViewModel duplicata = new DuplicataViewModel();
                    duplicata.Numero = item.nDup;
                    duplicata.Valor = item.vDup;
                    duplicata.Vecimento = item.dVenc;

                    model.Duplicatas.Add(duplicata);
                }
            }

            model.CalculoImposto = CriarCalculoImpostoViewModel(infNfe.total.ICMSTot);
            ExtrairTotaisReformaTributaria(model.CalculoImposto, infNfe.total);

            var issqnTotal = infNfe.total.ISSQNtot;

            if (issqnTotal != null)
            {
                var c = model.CalculoIssqn;
                c.InscricaoMunicipal = infNfe.emit.IM;
                c.BaseIssqn = issqnTotal.vBC;
                c.ValorTotalServicos = issqnTotal.vServ;
                c.ValorIssqn = issqnTotal.vISS;
                c.Mostrar = true;
            }

            var transp = infNfe.transp;
            var transportadora = transp?.transporta;
            var transportadoraModel = model.Transportadora;

            // O grupo transp é obrigatório no leiaute, mas sem ele os campos do transportador apenas ficam em branco.
            transportadoraModel.ModalidadeFrete = transp != null ? (int)transp.modFrete : 9;

            if (transp?.veicTransp != null)
            {
                transportadoraModel.VeiculoUf = transp.veicTransp.UF;
                transportadoraModel.CodigoAntt = transp.veicTransp.RNTC;
                transportadoraModel.Placa = transp.veicTransp.placa;
            }

            if (transportadora != null)
            {
                transportadoraModel.RazaoSocial = transportadora.xNome;
                transportadoraModel.EnderecoUf = transportadora.UF;
                transportadoraModel.CnpjCpf = !String.IsNullOrWhiteSpace(transportadora.CNPJ) ? transportadora.CNPJ : transportadora.CPF;
                transportadoraModel.EnderecoLogadrouro = transportadora.xEnder;
                transportadoraModel.Municipio = transportadora.xMun;
                transportadoraModel.Ie = transportadora.IE;
            }


            var vol = transp?.vol?.FirstOrDefault();

            if (vol != null)
            {
                transportadoraModel.QuantidadeVolumes = vol.qVol;
                transportadoraModel.Especie = vol.esp;
                transportadoraModel.Marca = vol.marca;
                transportadoraModel.Numeracao = vol.nVol;
                transportadoraModel.PesoBruto = vol.pesoB;
                transportadoraModel.PesoLiquido = vol.pesoL;

                // Os demais grupos vol, cada um como está no XML.
                transportadoraModel.VolumesAdicionais = transp.vol.Skip(1).Select(v => new VolumeViewModel
                {
                    QuantidadeVolumes = v.qVol,
                    Especie = v.esp,
                    Marca = v.marca,
                    Numeracao = v.nVol,
                    PesoBruto = v.pesoB,
                    PesoLiquido = v.pesoL
                }).ToList();
            }


            var infAdic = infNfe.infAdic;
            if (infAdic != null)
            {
                model.InformacoesComplementares = procNfe.NFe.infNFe.infAdic.infCpl;
                model.InformacoesAdicionaisFisco = procNfe.NFe.infNFe.infAdic.infAdFisco;
            }

            if (infProt != null)
                model.ProtocoloAutorizacao = String.Format(Formatador.Cultura, "{0} - {1}", infProt.nProt, infProt.dhRecbto.DateTimeOffsetValue.DateTime);

            ExtrairDatas(model, infNfe);

            // Data, hora e justificativa da entrada em contingência, informadas em destaque no DANFE.
            if (model.TipoEmissao != FormaEmissao.Normal)
            {
                model.ContingenciaDataHora = ide.dhCont?.DateTimeOffsetValue.DateTime;
                model.ContingenciaJustificativa = ide.xJust;
            }

            if (model.IsContingenciaFormularioSeguranca)
                model.DadosNFeContingencia = MontarDadosNFeContingencia(infNfe, model.ChaveAcesso);

            return model;
        }

        private static LocalEntregaRetiradaViewModel CreateLocalRetiradaEntrega(LocalEntregaRetirada local)
        {
            var m = new LocalEntregaRetiradaViewModel()
            {
                NomeRazaoSocial = local.xNome,
                CnpjCpf = !String.IsNullOrWhiteSpace(local.CNPJ) ? local.CNPJ : local.CPF,
                InscricaoEstadual = local.IE,
                Bairro = local.xBairro,
                Municipio = local.xMun,
                Uf = local.UF,
                Cep = local.CEP,
                Telefone = local.fone
            };

            StringBuilder sb = new StringBuilder();
            sb.Append(local.xLgr);

            if (!String.IsNullOrWhiteSpace(local.nro))
            {
                sb.Append(", ").Append(local.nro);
            }

            if (!String.IsNullOrWhiteSpace(local.xCpl))
            {
                sb.Append(" - ").Append(local.xCpl);
            }

            m.Endereco = sb.ToString();

            return m;
        }
    }
}
