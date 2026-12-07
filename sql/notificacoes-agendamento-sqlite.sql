CREATE TABLE "NotificacoesAgendamento" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_NotificacoesAgendamento" PRIMARY KEY AUTOINCREMENT,
    "AgendamentoId" INTEGER NOT NULL REFERENCES "Agendamentos" ("Id") ON DELETE RESTRICT,
    "NovoAgendamentoId" INTEGER NULL REFERENCES "Agendamentos" ("Id") ON DELETE RESTRICT,
    "Tipo" TEXT NOT NULL,
    "EnviadoEmUtc" TEXT NULL,
    "ReservadoAteUtc" TEXT NULL
);
CREATE UNIQUE INDEX "IX_NotificacoesAgendamento_AgendamentoId" ON "NotificacoesAgendamento" ("AgendamentoId");
CREATE INDEX "IX_NotificacoesAgendamento_NovoAgendamentoId" ON "NotificacoesAgendamento" ("NovoAgendamentoId");
CREATE INDEX "IX_NotificacoesAgendamento_EnviadoEmUtc" ON "NotificacoesAgendamento" ("EnviadoEmUtc");
