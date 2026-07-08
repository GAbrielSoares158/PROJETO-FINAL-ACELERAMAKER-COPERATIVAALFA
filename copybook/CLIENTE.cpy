      *> ============================================================
      *> COPYBOOK: CLIENTE
      *> Contrato único de dados entre a API .NET e o programa COBOL.
      *> Qualquer alteração de layout deve ser feita SOMENTE aqui.
      *> Tamanho total do registro: 179 caracteres (fixo).
      *> ============================================================
           05  CLI-OPERACAO            PIC X(1).
      *>      'C' = Consulta / formatação de exibição
      *>      'A' = Atualização / validação de contato
           05  CLI-CODIGO              PIC 9(6).
           05  CLI-NOME                PIC X(40).
           05  CLI-TELEFONE            PIC X(20).
           05  CLI-EMAIL               PIC X(50).
           05  CLI-STATUS              PIC X(2).
      *>      '00' = OK
      *>      '01' = Telefone inválido
      *>      '02' = Email inválido
      *>      '99' = Operação inválida
           05  CLI-MENSAGEM            PIC X(60).
