# MoneyManager — decisões

## Validação sem projeto de testes

Por decisão do responsável do projeto, usar compilação, verificações existentes e cenários manuais reproduzíveis. Para cada correção, indicar dados fictícios, passos, resultado esperado e resultado observado. Se faltar ambiente, identificar o que ficou por validar. Consultar os [casos de regressão](MAINTENANCE.md).

## Identidade e propriedade dos documentos

Os oito serviços usam a identidade autenticada para filtrar documentos e definir o proprietário nas inserções e substituições. O estado de autenticação tem de estar disponível no momento da operação síncrona. A chave continua a ser `oid` ou, apenas na sua ausência, `NameIdentifier`, na mesma identidade. Um valor vazio ou só com espaços invalida a operação.

Não houve migração de dados. Antes de alterar a chave, verificar os tenants aceites e a correspondência com os documentos existentes. Os [testes de isolamento](MAINTENANCE.md) cobrem utilizadores com identificadores distintos.

## Registo futuro

Para decisões sobre datas, dinheiro, identidade ou arquitetura, indicar a decisão, motivo, consequências, compatibilidade e referência quando disponível. As [questões de calendário](MAINTENANCE.md) estão em aberto.
