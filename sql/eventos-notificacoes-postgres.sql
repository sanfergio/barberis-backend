DROP INDEX "IX_NotificacoesAgendamento_AgendamentoId";
ALTER TABLE "NotificacoesAgendamento"
    ADD COLUMN "CriadoEmUtc" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ADD COLUMN "EnviadoParceiroEmUtc" timestamp with time zone NULL,
    ADD COLUMN "LidoEmUtc" timestamp with time zone NULL;
CREATE UNIQUE INDEX "IX_NotificacoesAgendamento_AgendamentoId_Tipo"
    ON "NotificacoesAgendamento" ("AgendamentoId", "Tipo");
CREATE INDEX "IX_NotificacoesAgendamento_AgendamentoId"
    ON "NotificacoesAgendamento" ("AgendamentoId");
