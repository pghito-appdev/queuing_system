
    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/queuinghub")
        .withAutomaticReconnect([0, 2000, 5000, 10000]) // immediate, 2s, 5s, 10s
        .build();

    // Connection lifecycle logs
    connection.onreconnecting(error => {
        console.warn("SignalR reconnecting...", error);
    });

    connection.onreconnected(connectionId => {
        console.log("SignalR reconnected. ConnectionId:", connectionId);
    });

connection.onclose(error => {
        forceReconnect();
        console.error("SignalR connection closed.", error);
    });

    async function startConnection() {
        try {
            await connection.start();
            console.log("SignalR connected");
        } catch (err) {
            console.error("Connection failed. Retrying...", err);
            setTimeout(startConnection, 5000);
        }
    }


    async function forceReconnect() {
        if (connection.state === signalR.HubConnectionState.Disconnected) {
            setTimeout(startConnection, 3000);
        }
    }
    startConnection();