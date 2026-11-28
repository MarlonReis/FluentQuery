# ADR 0002: entrada XML em `XmlQuery.FromXml` (e não `Query.FromXml`)

- Status: aceito (Fase 0)
- Data: 2026-11-28

## Contexto

O brief descreve `Query.FromXml(xml).As<T>().FromItem()`, mas também exige que o núcleo não dependa de XML.
`Query` é uma classe estática do núcleo, e o C# 12 (SDK .NET 8) não permite acrescentar membros estáticos a ela
a partir de outro assembly (extensões estáticas só existem a partir do C# 14).

## Decisão

O pacote `FluentQuery.Xml` expõe `XmlQuery.FromXml(xml).As<T>().FromItem()`. A resolução do desserializador
segue a ordem original: delegate informado, método estático `T Deserialize(string)`, `XmlSerializer`.
O `XmlSerializer` lê por um `XmlReader` com DTD proibido, sem resolvedor externo e com limite de tamanho (anti-XXE).

## Consequências

- **Quebra** em relação ao nome original `Query.FromXml` (registrada no CHANGELOG).
- Ao adotar C# 14 (net10.0), é possível oferecer `Query.FromXml` como extensão estática, mantendo `XmlQuery`.
- A troca da convenção por reflexão por `IXmlDeserializable<T>` fica para a Fase 6 (AOT).
