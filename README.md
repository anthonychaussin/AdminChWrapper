# Swiss Registre IDE@OFS API Client Library

| Maintainability | Tests | Coverage |
| :---: | :----: | :------: |
| ![Static Badge](https://img.shields.io/badge/Maintainability-91%25-green) | ![Unit tests](https://img.shields.io/github/actions/workflow/status/anthonychaussin/AdminChWrapper/dotnet.yml) | ![Static Badge](https://img.shields.io/badge/Coverage-87.5%25-green)|

## Description

The **AdminChWrapper** is a .NET 11 C# library designed to simplify interaction with the Swiss Registre IDE@OFS API. It provides an easy-to-use interface to access and manage commercial registry data.

## Features

- Easy integration with the Swiss Commercial Registry API
- Structured error handling (`InvalidVatException`)
- Synchronous and asynchronous lookup APIs
- Local organisation cache
- Example usage and tests included

## Requirements

- .NET 11 SDK (`11.0.100` or newer with feature roll-forward)

## Getting Started

```csharp
using AdminChWrapper.Api;
using AdminChWrapper.Models;

var api = new SearchApi();
Company company = await api.VatSearchAsync<Company>("CHE-123.456.789");
Console.WriteLine($"Company Name: {company.Name}");
Console.WriteLine($"Address: {company.Address}");
```

## Documentation

The full documentation can be found [here](https://www.bfs.admin.ch/bfs/fr/home/registres/registre-entreprises/numero-identification-entreprises/registre-ide/interfaces-ide.assetdetail.24605174.html).

## Contributing

Contributions are welcome!

- Fork the repository
- Create a feature branch (`git checkout -b feature/AmazingFeature`)
- Commit your changes (`git commit -m 'Add some AmazingFeature'`)
- Push to the branch (`git push origin feature/AmazingFeature`)
- Open a pull request

## License

This project is licensed under the MIT License — see the LICENSE file for details.

## Acknowledgements

Thanks to the Confédération Suisse for providing the API.
