# Room Management Feature

## Overview
This feature allows users to manage rooms and their associated services in the clinic management system.

## Components Added

### Controller
- **Location**: `Website/Controllers/RoomController.cs`
- **Features**:
  - Index: Display all rooms with their departments, types, and service counts
  - Details: View detailed information about a specific room and its services
  - Create: Add new rooms with department, room type, and service assignments
  - Edit: Update existing room information and service assignments
  - Delete: Remove rooms from the system

### Views

#### Index.cshtml
- Lists all rooms in a table format
- Shows room code, title, type, department, address, and service count
- Includes search functionality
- Export and print capabilities
- Action buttons for view, edit, and delete operations

#### Create.cshtml
- Form to add new rooms
- Fields: Room Code (optional), Room Title, Department, Room Type, Address
- Multi-select checkbox list for assigning services to the room
- Validation support

#### Edit.cshtml
- Form to edit existing room information
- Pre-populated fields with current room data
- Multi-select checkbox list showing currently assigned services
- Validation support

#### Details.cshtml
- Displays complete room information
- Shows summary statistics (service count)
- Lists all services available in the room in a table format
- Links to service details
- Quick access to edit and delete functions

### Navigation
- **Menu Item Added**: A new menu item "اتاق‌ها" (Rooms) has been added to the sidebar in `_DashboardLayout.cshtml`
- **Icon**: fa-door-open
- **Location**: Between "خدمات" (Services) and "استان‌ها" (States) in the sidebar

## Features

### Room-Service Relationship
- Rooms can have multiple services assigned to them
- The relationship is many-to-many
- Services can be selected during room creation and editing
- Service details are displayed on the room details page

### User Interface
- Consistent with existing application design using AdminLTE theme
- RTL (Right-to-Left) support for Persian/Farsi language
- Responsive design
- Bootstrap-based styling
- Modal dialogs for delete confirmations

### Functionality
- Search and filter rooms
- Export room data to CSV
- Print room listings
- Full CRUD operations (Create, Read, Update, Delete)
- Success and error message notifications using TempData

## Database Schema
The feature uses the following models:
- **Room**: Main entity with RoomId, RoomCode, RoomTitle, RoomTypeId, DepartmentId, Address
- **RoomType**: Lookup table for room types
- **Service**: Many-to-many relationship with Room

## Usage
1. Navigate to "اتاق‌ها" (Rooms) in the sidebar menu
2. Click "افزودن اتاق جدید" to create a new room
3. Fill in the room information and select associated services
4. Click "ذخیره" to save the room
5. Use action buttons to view details, edit, or delete rooms

## Technical Notes
- The controller includes proper error handling and validation
- Services are loaded eagerly using Entity Framework Include() for better performance
- The many-to-many relationship is managed through Entity Framework's navigation properties
- All forms include anti-forgery token validation for security

