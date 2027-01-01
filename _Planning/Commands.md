Planning:
---------
Dashboard's main page, create a section for daily scheduling.
in the UI, present users with a list, in the right side of the screen, it must say the hour the user wants to schedule (like 12, 13, 14, 15, etc...).
In front of each hour there must be a text field, that allows a user to enter a name, once the user starts typing, a menu must appear, at the cursor's position, containing a list Patients having their Full Name containing the text entered or their NationalCode starting with that text.
once the user hits Enter key on their keyboard, the item that is highlighted in the menu must be selected.
the selections must appear as a badge at the top of the text field with a X button on it to allow user to remove it.
in the code, we must send a Dictionary of PatientIds and the Hour to an endpoint in the @AppointmentController.cs which then will be used to process the list and update schedules in the database based on that, deleting, or adding items to the list of Appointments.



The Hour Range, must be configurable based on a new table called Availability Patterns.
Which contains the following pattern
Day of week (int), StartTime, EndTime, StartDate, EndDate, IsActive

There must be a horizontal list of Month day's (Persian calendar format), at the top of this section.
Once the user taps on any Month day, at the bottom of this horizontal ribbon, it must show the UI I described before.

Default values for new appointments must be the following:
RoomId -> once the user types in the patient name or id, they will type a coma and then the room id (like "Smith, 1" which means Mr Smith will be attended at the room 1) 
EmployeeId -> the default Employee of the room (@ResponsibleEmployeeId)
ServiceId -> the default Employee of the room (@DefaultServiceId)
AppointmentStatusId -> 1 - Scheduled
Appointment duration -> DefaultServiceId's duration


Endpoint behavior must be to delete all existing appointments of the day and create new items based on the dictionary.

CreatedBy must be based on the current user's UserId. for now hard code it as 0.