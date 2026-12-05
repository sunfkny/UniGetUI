#!/usr/bin/env dotnet
#:property PublishAot=false
#:include lib/IntegrityTree.cs

if (args is not [var directory])
{
    Console.Error.WriteLine("Usage: integrity DIRECTORY");
    return 1;
}

IntegrityTree.Generate(directory);
return 0;
