ALTER TABLE "NotificacoesAgendamento"
    ADD COLUMN "DataHoraEventoUtc" timestamp with time zone NULL,
    ADD COLUMN "DataHoraAnteriorUtc" timestamp with time zone NULL;

DROP INDEX "IX_NotificacoesAgendamento_AgendamentoId_Tipo";
CREATE INDEX "IX_NotificacoesAgendamento_AgendamentoId_Tipo"
    ON "NotificacoesAgendamento" ("AgendamentoId", "Tipo");
