using System;
namespace EquipamentosApi.Models;

public class Equipamento
{
        public int Id { get; set; }
        public string nome { get; set; } = "";
        public string descricao { get; set; } = "";
        public bool Excluido { get; set; } = false;
}

public class EquipamentoPatch
{
        public string? nome { get; set; }
        public string? descricao { get; set; }
}

