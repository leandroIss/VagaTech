namespace VagaTech.Domain.Enums;

public enum Plano { Free = 0, Pro = 1 }
public enum PerfilUsuario { Usuario = 0, Admin = 1 }
public enum TipoEspaco { Corredor, Hall, PracaDeCirculacao, Quiosque, SalaComercial, Coworking }

/// <summary>Valores numéricos são usados pela constraint anti-overbooking (0 e 1 bloqueiam o período).</summary>
public enum StatusReserva { Pendente = 0, Confirmada = 1, Recusada = 2, Cancelada = 3 }

public enum StatusAssinatura { Pendente, Ativa, Cancelada, Expirada }
public enum OrigemDestaque { IncluidoNoPro, Avulso }
public enum PeriodoCobranca { Mensal, Anual }
