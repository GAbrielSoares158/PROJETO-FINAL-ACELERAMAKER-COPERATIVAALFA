      *> ============================================================
      *> PROGRAMA: CADCLI
      *> Sistema legado de processamento cadastral da Cooperativa Alfa.
      *> Recebe um registro de cliente (layout do copybook CLIENTE),
      *> valida/formata conforme a operação solicitada e devolve o
      *> registro processado com um status de retorno.
      *>
      *> Integração: chamado pela API .NET como processo externo,
      *> trocando dados por arquivo de layout fixo (registro único),
      *> preservando o legado como motor de processamento das regras
      *> de negócio do cadastro.
      *>
      *> Uso:  CADCLI <arquivo_entrada> <arquivo_saida>
      *> ============================================================
       IDENTIFICATION DIVISION.
       PROGRAM-ID. CADCLI.

       ENVIRONMENT DIVISION.
       INPUT-OUTPUT SECTION.
       FILE-CONTROL.
           SELECT ARQ-ENTRADA ASSIGN TO WS-ARQ-ENTRADA
               ORGANIZATION IS LINE SEQUENTIAL.
           SELECT ARQ-SAIDA ASSIGN TO WS-ARQ-SAIDA
               ORGANIZATION IS LINE SEQUENTIAL.

       DATA DIVISION.
       FILE SECTION.
       FD  ARQ-ENTRADA.
       01  REG-ENTRADA.
           COPY "CLIENTE.cpy".

       FD  ARQ-SAIDA.
       01  REG-SAIDA                   PIC X(179).

       WORKING-STORAGE SECTION.
       01  WS-ARQ-ENTRADA              PIC X(200).
       01  WS-ARQ-SAIDA                PIC X(200).

       01  WS-CONTADORES.
           05  WS-I                    PIC 9(3) VALUE 0.
           05  WS-DIGITOS              PIC 9(3) VALUE 0.
           05  WS-QT-ARROBA            PIC 9(3) VALUE 0.
           05  WS-QT-PONTO             PIC 9(3) VALUE 0.
           05  WS-QT-ESPACO            PIC 9(3) VALUE 0.

       01  WS-FLAGS.
           05  WS-TEL-VALIDO           PIC X VALUE 'N'.
           05  WS-EMAIL-VALIDO         PIC X VALUE 'N'.

       01  WS-CHAR                     PIC X.

       PROCEDURE DIVISION.

       100-PRINCIPAL.
           DISPLAY 1 UPON ARGUMENT-NUMBER
           ACCEPT WS-ARQ-ENTRADA FROM ARGUMENT-VALUE
           DISPLAY 2 UPON ARGUMENT-NUMBER
           ACCEPT WS-ARQ-SAIDA FROM ARGUMENT-VALUE

           PERFORM 200-LER-ENTRADA
           PERFORM 300-VALIDAR-TELEFONE
           PERFORM 400-VALIDAR-EMAIL
           PERFORM 500-PROCESSAR-OPERACAO
           PERFORM 600-GRAVAR-SAIDA

           STOP RUN.

       200-LER-ENTRADA.
           OPEN INPUT ARQ-ENTRADA
           READ ARQ-ENTRADA
               NOT AT END
                   CONTINUE
           END-READ
           CLOSE ARQ-ENTRADA.

       300-VALIDAR-TELEFONE.
           MOVE 0 TO WS-DIGITOS
           PERFORM VARYING WS-I FROM 1 BY 1 UNTIL WS-I > 20
               MOVE CLI-TELEFONE(WS-I:1) TO WS-CHAR
               IF WS-CHAR >= '0' AND WS-CHAR <= '9'
                   ADD 1 TO WS-DIGITOS
               END-IF
           END-PERFORM
           IF WS-DIGITOS >= 8
               MOVE 'S' TO WS-TEL-VALIDO
           ELSE
               MOVE 'N' TO WS-TEL-VALIDO
           END-IF.

       400-VALIDAR-EMAIL.
           MOVE 0 TO WS-QT-ARROBA
           MOVE 0 TO WS-QT-PONTO
           MOVE 0 TO WS-QT-ESPACO
           INSPECT FUNCTION TRIM(CLI-EMAIL) TALLYING
               WS-QT-ARROBA FOR ALL '@'
           INSPECT FUNCTION TRIM(CLI-EMAIL) TALLYING
               WS-QT-PONTO FOR ALL '.'
           INSPECT FUNCTION TRIM(CLI-EMAIL) TALLYING
               WS-QT-ESPACO FOR ALL ' '
           IF WS-QT-ARROBA = 1 AND WS-QT-PONTO >= 1
               AND WS-QT-ESPACO = 0 AND CLI-EMAIL NOT = SPACES
               MOVE 'S' TO WS-EMAIL-VALIDO
           ELSE
               MOVE 'N' TO WS-EMAIL-VALIDO
           END-IF.

       500-PROCESSAR-OPERACAO.
           EVALUATE CLI-OPERACAO
               WHEN 'C'
                   MOVE '00' TO CLI-STATUS
                   MOVE 'CONSULTA PROCESSADA' TO CLI-MENSAGEM
               WHEN 'A'
                   IF WS-TEL-VALIDO = 'N'
                       MOVE '01' TO CLI-STATUS
                       MOVE 'TELEFONE INVALIDO' TO CLI-MENSAGEM
                   ELSE
                       IF WS-EMAIL-VALIDO = 'N'
                           MOVE '02' TO CLI-STATUS
                           MOVE 'EMAIL INVALIDO' TO CLI-MENSAGEM
                       ELSE
                           MOVE '00' TO CLI-STATUS
                           MOVE 'DADOS VALIDADOS' TO CLI-MENSAGEM
                       END-IF
                   END-IF
               WHEN OTHER
                   MOVE '99' TO CLI-STATUS
                   MOVE 'OPERACAO INVALIDA' TO CLI-MENSAGEM
           END-EVALUATE.

       600-GRAVAR-SAIDA.
           MOVE REG-ENTRADA TO REG-SAIDA
           OPEN OUTPUT ARQ-SAIDA
           WRITE REG-SAIDA
           CLOSE ARQ-SAIDA.
