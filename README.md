# Real-Time Chat Application

A production-ready real-time chat application backend built with .NET 8, SignalR, PostgreSQL, and Redis.

## Architecture

```
RealTimeChat/
├── src/
│   ├── RealTimeChat.Api/              # Main API Project (Controllers, Hubs, Middleware)
│   ├── RealTimeChat.Core/             # Domain Entities & Interfaces
│   ├── RealTimeChat.Application/      # Business Logic & Services
│   └── RealTimeChat.Infrastructure/   # Data Access & External Services
├── tests/
│   ├── RealTimeChat.UnitTests/
│   └── RealTimeChat.IntegrationTests/
├── docker/
├── docker-compose.yml
└── test-client.html
```

## Features

- **Real-time Messaging** - Instant message delivery via SignalR WebSockets
- **Group Chat** - Create and manage chat groups with roles (Owner, Admin, Moderator, Member)
- **Direct Messages** - Private messaging between users
- **User Presence** - Online/offline status tracking with Redis
- **Typing Indicators** - Real-time typing status
- **Message Reactions** - Add emoji reactions to messages
- **Message History** - Paginated message retrieval with search
- **Read Receipts** - Track message read status
- **JWT Authentication** - Secure token-based authentication with refresh tokens
- **User Blocking** - Block/unblock users
- **Invite Codes** - Generate time-limited invite codes for private groups
- **Scalable** - Redis backplane for horizontal scaling

## Technology Stack

- **.NET 8** - Latest LTS version
- **ASP.NET Core SignalR** - Real-time communication
- **PostgreSQL** - Primary database
- **Entity Framework Core 8** - ORM with code-first migrations
- **Redis** - Caching, presence tracking, SignalR backplane
- **JWT** - Authentication tokens
- **Docker** - Containerization

## Getting Started

### Prerequisites

- .NET 8 SDK
- Docker & Docker Compose
- PostgreSQL (or use Docker)
- Redis (or use Docker)

### Using Docker Compose (Recommended)

```bash
# Start all services
docker-compose up -d

# View logs
docker-compose logs -f api

# Stop services
docker-compose down
```

The API will be available at:
- HTTP: http://localhost:5000
- Swagger UI: http://localhost:5000

### Running Locally

1. Start PostgreSQL and Redis:
```bash
# Using Docker
docker run -d --name postgres -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=realtimechat -p 5432:5432 postgres:15-alpine
docker run -d --name redis -p 6379:6379 redis:7-alpine
```

2. Update connection strings in `appsettings.json` if needed

3. Run the application:
```bash
cd src/RealTimeChat.Api
dotnet run
```

4. Create database migrations:
```bash
cd src/RealTimeChat.Api
dotnet ef migrations add InitialCreate -p ../RealTimeChat.Infrastructure -s .
dotnet ef database update -p ../RealTimeChat.Infrastructure -s .
```

## API Endpoints

### Authentication
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/auth/register` | Register a new user |
| POST | `/api/auth/login` | Login and get tokens |
| POST | `/api/auth/refresh-token` | Refresh access token |
| POST | `/api/auth/revoke-token` | Logout (revoke token) |
| POST | `/api/auth/change-password` | Change password |

### Users
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/users/me` | Get current user profile |
| PUT | `/api/users/me` | Update profile |
| PUT | `/api/users/me/status` | Update status |
| GET | `/api/users/{userId}` | Get user by ID |
| GET | `/api/users/search` | Search users |
| POST | `/api/users/{userId}/block` | Block user |
| DELETE | `/api/users/{userId}/block` | Unblock user |

### Groups
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/groups` | Get user's groups |
| POST | `/api/groups` | Create group |
| GET | `/api/groups/{groupId}` | Get group details |
| PUT | `/api/groups/{groupId}` | Update group |
| DELETE | `/api/groups/{groupId}` | Delete group |
| POST | `/api/groups/{groupId}/join` | Join public group |
| POST | `/api/groups/join-by-code` | Join by invite code |
| POST | `/api/groups/{groupId}/leave` | Leave group |
| GET | `/api/groups/{groupId}/members` | Get members |
| POST | `/api/groups/{groupId}/invite` | Invite users |

### Messages (REST)
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/groups/{groupId}/messages` | Get message history |
| GET | `/api/groups/{groupId}/messages/search` | Search messages |
| GET | `/api/groups/{groupId}/messages/pinned` | Get pinned messages |

## SignalR Hubs

### Chat Hub (`/hubs/chat`)

**Client Methods (invoke):**
- `SendMessage(groupId, request)` - Send message
- `EditMessage(messageId, request)` - Edit message
- `DeleteMessage(groupId, messageId)` - Delete message
- `AddReaction(groupId, messageId, emoji)` - Add reaction
- `RemoveReaction(groupId, messageId, emoji)` - Remove reaction
- `JoinGroup(groupId)` - Join group
- `LeaveGroup(groupId)` - Leave group
- `StartTyping(groupId)` - Start typing indicator
- `StopTyping(groupId)` - Stop typing indicator
- `MarkAsRead(groupId, messageId)` - Mark as read
- `UpdateStatus(status)` - Update user status
- `PinMessage(groupId, messageId)` - Pin message
- `UnpinMessage(groupId, messageId)` - Unpin message

**Server Events (on):**
- `ReceiveMessage` - New message received
- `MessageEdited` - Message was edited
- `MessageDeleted` - Message was deleted
- `ReactionAdded` - Reaction added
- `ReactionRemoved` - Reaction removed
- `UserJoinedGroup` - User joined
- `UserLeftGroup` - User left
- `UserTyping` - User is typing
- `UserStoppedTyping` - User stopped typing
- `UserStatusChanged` - User status changed
- `OnlineUsers` - List of online users
- `MessagePinned` - Message was pinned
- `MessageUnpinned` - Message was unpinned
- `MessageRead` - Message was read
- `Error` - Error occurred

### Direct Message Hub (`/hubs/dm`)

**Client Methods:**
- `SendDirectMessage(receiverId, request)` - Send DM
- `MarkConversationAsRead(otherUserId)` - Mark conversation read
- `StartTypingDM(receiverId)` - Start typing
- `StopTypingDM(receiverId)` - Stop typing

**Server Events:**
- `ReceiveDirectMessage` - New DM received
- `ConversationRead` - Conversation marked as read
- `UserTypingDM` - User is typing in DM
- `UserStoppedTypingDM` - User stopped typing

## Testing

Open `test-client.html` in a browser to test the chat functionality interactively.

## Configuration

Key configuration in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=realtimechat;Username=postgres;Password=postgres",
    "Redis": "localhost:6379"
  },
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
    "Issuer": "RealTimeChat",
    "Audience": "RealTimeChatUsers",
    "AccessTokenExpirationMinutes": 60,
    "RefreshTokenExpirationDays": 7
  }
}
```

## Scaling

The application is designed for horizontal scaling:

1. **Multiple API instances** - SignalR messages are distributed via Redis backplane
2. **Presence tracking** - User online status stored in Redis
3. **Session state** - JWT tokens are stateless
4. **Database** - PostgreSQL can be scaled with read replicas

## Security Considerations

- Change the JWT secret key in production
- Use HTTPS in production
- Configure CORS properly for your domains
- Implement rate limiting for production use
- Use proper password requirements

## License

MIT
