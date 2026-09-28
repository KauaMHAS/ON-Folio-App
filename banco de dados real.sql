-- ============================================================
-- Script de criação do banco de dados com base no DER fornecido
-- SGBD alvo: Microsoft SQL Server (SSMS)
-- Objetivo: apenas armazenamento de dados (sem regras/triggers)
-- ============================================================
drop database SaoriDb;
-- ------------------------------------------------------------
-- LEITOR
-- ------------------------------------------------------------
create database SaoriDb;
use SaoriDb;
CREATE TABLE leitor (
    id_leitor   INT IDENTITY(1,1) PRIMARY KEY,
    nome        VARCHAR(150),
    email       VARCHAR(150),
    senha       VARCHAR(255),
    bio             VARCHAR(500) NULL,
    data_nascimento DATE NULL,
    foto_url        VARCHAR(500) NULL
);

-- ------------------------------------------------------------
-- INSTITUICAO
-- ------------------------------------------------------------
CREATE TABLE instituicao (
    id_instituicao        INT IDENTITY(1,1) PRIMARY KEY,
    nome                  VARCHAR(150),
    telefone              VARCHAR(20),
    horario_funcionamento VARCHAR(100),
    endereco              VARCHAR(255),
    tipo                  VARCHAR(50)
);

-- ------------------------------------------------------------
-- STATUS_LIVRO
-- ------------------------------------------------------------
CREATE TABLE status_livro (
    status_livro VARCHAR(50) PRIMARY KEY
);

-- ------------------------------------------------------------
-- STATUS_TROCA
-- ------------------------------------------------------------
CREATE TABLE status_troca (
    id_status_troca INT IDENTITY(1,1) PRIMARY KEY,
    descricao       VARCHAR(50) NOT NULL DEFAULT ''
);

-- ------------------------------------------------------------
-- PONTO_TROCA
-- (relacionamento "possui" com Instituicao: (0,1) PontoTroca / (1,1) Instituicao
--  -> cada PontoTroca pertence a exatamente 1 Instituicao,
--     e cada Instituicao tem no máximo 1 PontoTroca -> FK UNIQUE)
-- Obs: no DER o atributo chave desta entidade aparece como "id_troca";
-- renomeado aqui para "id_ponto_troca" para não colidir com a PK de Troca.
-- ------------------------------------------------------------
CREATE TABLE ponto_troca (
    id_ponto_troca         INT IDENTITY(1,1) PRIMARY KEY,
    longitude              DECIMAL(10,6),
    horario_funcionamento  VARCHAR(100),
    nome                   VARCHAR(150),
    latitude               DECIMAL(10,6),
    endereco               VARCHAR(255),
    tipo                   VARCHAR(50),
    id_instituicao         INT NOT NULL UNIQUE
        REFERENCES instituicao (id_instituicao)
);

-- ------------------------------------------------------------
-- LISTA_DESEJOS
-- (relacionamento "possui" com Leitor: (1,1)/(1,1) -> 1 para 1)
-- ------------------------------------------------------------
CREATE TABLE lista_desejos (
    id            INT IDENTITY(1,1) PRIMARY KEY,
    data_criacao  DATE,
    id_leitor     INT NOT NULL UNIQUE
        REFERENCES leitor (id_leitor)
);

-- ------------------------------------------------------------
-- TROCA
-- (relacionamento "realiza" com Leitor: (1,1) Leitor / (0,n) Troca
--  -> cada Troca tem exatamente 1 Leitor)
-- (relacionamento "possui" com StatusTroca: (1,1) StatusTroca / (1,n) Troca
--  -> cada Troca tem exatamente 1 StatusTroca)
-- ------------------------------------------------------------
CREATE TABLE troca (
    id_troca            INT IDENTITY(1,1) PRIMARY KEY,
    pontos_gerados      INT,
    data_retirada       DATE,
    data_entrega        DATE,
    id_status_troca     INT NOT NULL
        REFERENCES status_troca (id_status_troca),
    id_leitor           INT NOT NULL
        REFERENCES leitor (id_leitor),
    id_leitor_receptor  INT NULL
        REFERENCES leitor (id_leitor),
    id_ponto_troca      INT NULL
        REFERENCES ponto_troca (id_ponto_troca)
);

-- ------------------------------------------------------------
-- LIVRO
-- (relacionamento "contém" com ListaDesejos: (1,1) ListaDesejos / (0,n) Livro
--  -> cada Livro pertence a exatamente 1 ListaDesejos)
-- (relacionamento "possui" com StatusLivro: (1,1) StatusLivro / (1,n) Livro
--  -> cada Livro tem exatamente 1 StatusLivro)
-- (relacionamento "envolve" com Troca: (0,1) Troca / (1,n) Livro
--  -> cada Livro está associado a 0 ou 1 Troca)
-- ------------------------------------------------------------
CREATE TABLE livro (
    id_livro         INT IDENTITY(1,1) PRIMARY KEY,
    status           VARCHAR(50),
    estado           VARCHAR(50),
    titulo           VARCHAR(255),
    autor            VARCHAR(150),
    edicao           VARCHAR(50),
    genero           VARCHAR(100),
    id_lista_desejos INT NOT NULL
        REFERENCES lista_desejos (id),
    status_livro     VARCHAR(50) NOT NULL
        REFERENCES status_livro (status_livro),
    id_troca         INT
        REFERENCES troca (id_troca),
    id_ponto_troca   INT NULL
        REFERENCES ponto_troca (id_ponto_troca),
    foto_url         VARCHAR(500) NULL,
    descricao        VARCHAR(1000) NULL
);

-- ------------------------------------------------------------
-- RESERVA
-- (relacionamento "faz" com Leitor: (1,1) Leitor / (0,n) Reserva
--  -> cada Reserva tem exatamente 1 Leitor)
-- (relacionamento "referente" com PontoTroca: (1,1) PontoTroca / (0,n) Reserva
--  -> cada Reserva está associada a exatamente 1 PontoTroca)
-- ------------------------------------------------------------
CREATE TABLE reserva (
    id_reserva      INT IDENTITY(1,1) PRIMARY KEY,
    data_reserva    DATE,
    status          VARCHAR(50),
    id_leitor       INT NOT NULL
        REFERENCES leitor (id_leitor),
    id_ponto_troca  INT NOT NULL
        REFERENCES ponto_troca (id_ponto_troca)
);

-- ------------------------------------------------------------
-- NOTIFICACAO
-- (relacionamento "recebe" com Leitor: (1,1) Leitor / (0,n) Notificacao
--  -> cada Notificacao tem exatamente 1 Leitor)
-- ------------------------------------------------------------
CREATE TABLE notificacao (
    id_notificacao  INT IDENTITY(1,1) PRIMARY KEY,
    mensagem        VARCHAR(MAX),
    data_envio      DATETIME,
    lida            BIT DEFAULT 0,
    id_leitor       INT NOT NULL
        REFERENCES leitor (id_leitor)
);

CREATE TABLE interesse (
    id_interesse    INT IDENTITY(1,1) PRIMARY KEY,
    titulo          VARCHAR(255) NOT NULL,
    autor           VARCHAR(150) NULL,
    genero          VARCHAR(100) NULL,
    data_adicionado DATETIME NOT NULL DEFAULT GETDATE(),
    id_leitor       INT NOT NULL
        REFERENCES leitor (id_leitor)
        ON DELETE CASCADE
);

CREATE TABLE match_troca (
    id_match      INT IDENTITY(1,1) PRIMARY KEY,
    status        VARCHAR(20) NOT NULL DEFAULT 'Pendente'
        CONSTRAINT CK_match_troca_status CHECK (status IN ('Pendente','Aceito','Recusado','Cancelado')),
    data_criacao  DATETIME NOT NULL DEFAULT GETDATE(),
    id_leitor_a   INT NOT NULL REFERENCES leitor (id_leitor),
    id_livro_a    INT NOT NULL REFERENCES livro (id_livro),
    id_leitor_b   INT NOT NULL REFERENCES leitor (id_leitor),
    id_livro_b    INT NOT NULL REFERENCES livro (id_livro),
    CONSTRAINT uq_match_livros UNIQUE (id_livro_a, id_livro_b)
);


CREATE TABLE mensagem_chat (
    id_mensagem          INT IDENTITY(1,1) PRIMARY KEY,
    texto                VARCHAR(1000) NOT NULL,
    data_envio           DATETIME NOT NULL DEFAULT GETDATE(),
    lida                 BIT NOT NULL DEFAULT 0,
    id_match             INT NOT NULL REFERENCES match_troca (id_match),
    id_leitor_remetente  INT NOT NULL REFERENCES leitor (id_leitor)
);

CREATE TABLE foto_livro (
    id_foto   INT IDENTITY(1,1) PRIMARY KEY,
    url       VARCHAR(500) NOT NULL,
    ordem     INT NOT NULL DEFAULT 0,
    id_livro  INT NOT NULL
        REFERENCES livro (id_livro)
        ON DELETE CASCADE
);

CREATE TABLE curtida (
    id_curtida  INT IDENTITY(1,1) PRIMARY KEY,
    tipo        VARCHAR(10) NOT NULL CHECK (tipo IN ('Like','Pass')),
    data_acao   DATETIME NOT NULL DEFAULT GETDATE(),
    id_leitor   INT NOT NULL REFERENCES leitor (id_leitor),
    id_livro    INT NOT NULL REFERENCES livro (id_livro),
    CONSTRAINT uq_curtida UNIQUE (id_leitor, id_livro)
);

CREATE TABLE preferencia_genero (
    id_preferencia_genero INT IDENTITY(1,1) PRIMARY KEY,
    genero VARCHAR(50) NOT NULL,
    id_leitor INT NOT NULL REFERENCES leitor(id_leitor) ON DELETE CASCADE
);

CREATE TABLE preferencia_autor (
    id_preferencia_autor INT IDENTITY(1,1) PRIMARY KEY,
    autor VARCHAR(150) NOT NULL,
    id_leitor INT NOT NULL REFERENCES leitor(id_leitor) ON DELETE CASCADE
);

CREATE TABLE preferencia_idioma (
    id_preferencia_idioma INT IDENTITY(1,1) PRIMARY KEY,
    idioma VARCHAR(50) NOT NULL,
    id_leitor INT NOT NULL REFERENCES leitor(id_leitor) ON DELETE CASCADE
);

CREATE TABLE bloqueio (
    id_bloqueio INT IDENTITY(1,1) PRIMARY KEY,
    titulo VARCHAR(255) NOT NULL,
    autor VARCHAR(150) NULL,
    id_leitor INT NOT NULL REFERENCES leitor(id_leitor) ON DELETE CASCADE
);

ALTER TABLE leitor ADD faixa_etaria_preferida VARCHAR(30) NULL;
ALTER TABLE livro ADD idioma VARCHAR(50) NULL;
ALTER TABLE livro ADD faixa_etaria VARCHAR(30) NULL;

   SELECT * FROM foto_livro ORDER BY id_livro, ordem;

-- Insere os status manualmente (o "HasData" do EF só funciona com migrations,
-- e como criamos as tabelas na mão via script, precisamos inserir na mão também)
SET IDENTITY_INSERT status_troca ON;
INSERT INTO status_troca (id_status_troca, descricao) VALUES
    (1, 'Agendada'),
    (2, 'EmAndamento'),
    (3, 'Concluida'),
    (4, 'Cancelada');
SET IDENTITY_INSERT status_troca OFF;

-- Status de livro (mesma lógica: seed manual, já que não usamos migrations)
INSERT INTO status_livro (status_livro) VALUES
    ('Disponivel'), ('Reservado'), ('EmTroca'), ('Indisponivel');
    SELECT * FROM livro;


SELECT * FROM interesse;

SELECT * FROM status_troca;
SELECT * FROM status_livro;

SELECT name FROM sys.tables ORDER BY name;

SELECT * FROM mensagem_chat ORDER BY id_mensagem DESC;
SELECT id_match, id_leitor_a, id_leitor_b, id_livro_a, id_livro_b FROM match_troca;

SELECT * FROM curtida;