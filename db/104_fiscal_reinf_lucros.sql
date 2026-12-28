-- Fiscal › Obrigações › EFD-Reinf (Lucros R-4000): registro de distribuição de lucros e dividendos aos sócios
-- (PF e PJ) e geração dos eventos da série R-4000 (R-4010, R-4020 e R-4099, natureza 12001).

CREATE TABLE fiscal.distribuicao_lucro (
    id                  BIGSERIAL PRIMARY KEY,
    empresa_id          BIGINT        NOT NULL REFERENCES core.empresa (id) ON DELETE CASCADE,
    socio_id            BIGINT        NOT NULL REFERENCES core.socio (id) ON DELETE CASCADE,
    competencia         DATE          NOT NULL CHECK (competencia = date_trunc('month', competencia)::date),
    data_pagamento      DATE          NOT NULL,
    valor               NUMERIC(15,2) NOT NULL CHECK (valor > 0),
    natureza_rendimento VARCHAR(5)    NOT NULL DEFAULT '12001',
    observacao          VARCHAR(200),
    criado_em           TIMESTAMPTZ   NOT NULL DEFAULT now(),
    criado_por          BIGINT        REFERENCES core.usuario (id) ON DELETE SET NULL
);

CREATE INDEX idx_distribuicao_lucro_empresa_comp ON fiscal.distribuicao_lucro (empresa_id, competencia, data_pagamento);

CREATE TABLE fiscal.reinf_evento (
    id          BIGSERIAL PRIMARY KEY,
    empresa_id  BIGINT      NOT NULL REFERENCES core.empresa (id) ON DELETE CASCADE,
    competencia DATE        NOT NULL CHECK (competencia = date_trunc('month', competencia)::date),
    tipo        VARCHAR(10) NOT NULL CHECK (tipo IN ('R-4010', 'R-4020', 'R-4099')),
    referencia  VARCHAR(60) NOT NULL,
    evento_id   VARCHAR(40) NOT NULL,
    xml         TEXT        NOT NULL,
    status      VARCHAR(15) NOT NULL DEFAULT 'GERADO' CHECK (status IN ('GERADO', 'EXPORTADO', 'ENVIADO', 'PROCESSADO')),
    recibo      VARCHAR(40),
    gerado_em   TIMESTAMPTZ NOT NULL DEFAULT now(),
    gerado_por  BIGINT      REFERENCES core.usuario (id) ON DELETE SET NULL,
    CONSTRAINT uq_reinf_evento UNIQUE (empresa_id, competencia, tipo, referencia)
);

CREATE INDEX idx_reinf_evento_empresa_comp ON fiscal.reinf_evento (empresa_id, competencia, tipo);

CREATE TRIGGER trg_auditoria AFTER INSERT OR UPDATE OR DELETE ON fiscal.distribuicao_lucro FOR EACH ROW EXECUTE FUNCTION core.fn_auditoria();
CREATE TRIGGER trg_auditoria AFTER INSERT OR UPDATE OR DELETE ON fiscal.reinf_evento FOR EACH ROW EXECUTE FUNCTION core.fn_auditoria();
