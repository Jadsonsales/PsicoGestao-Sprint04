using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PsicoGestao.Api.DTOs;

public record CriarMovimentacaoDto(
    string Tipo,
    string Categoria,
    string Descricao,
    decimal Valor,
    DateTime DataVencimento,
    bool Pago
);