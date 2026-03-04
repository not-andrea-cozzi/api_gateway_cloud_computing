#!/bin/bash

# Salva i PID di ogni processo
dotnet run --project Gateway/Gateway.csproj &
PIDS+=($!)
dotnet run --project BooksMS/BooksMS.csproj &
PIDS+=($!)
dotnet run --project MovieMS/MovieMS.csproj &
PIDS+=($!)
dotnet run --project Frontend/Frontend.csproj &
PIDS+=($!)

# Quando premi Ctrl+C, killa tutti i figli
cleanup() {
    echo "Stopping all services..."
    kill "${PIDS[@]}" 2>/dev/null
    wait "${PIDS[@]}" 2>/dev/null
    echo "All services stopped."
}

trap cleanup SIGINT SIGTERM

wait
