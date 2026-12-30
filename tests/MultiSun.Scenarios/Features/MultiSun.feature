Feature: MultiSun

  # Baseline without MultiSun's wide systems: with TitanWorlds' settings sync the client generates the host's galaxy, so the peers'
  # snapshots equal after the join.
  Scenario: MS01 a client joins a default TitanWorlds game
    Given a new default game with host
    When client A joins
    And every peer takes a screenshot named "joined"
    Then all peers agree
    And no peer logged an error

  # A world that is not the menu's default, played and saved by the host, then hosted from that save.
  Scenario: MS02 a client joins a hosted TitanWorlds save with a central binary and Dark Fog
    Given the host plays a new TitanWorlds game from the profile "central-binary" with Dark Fog
    And the host saves the game as "ms02"
    And the host hosts the saved game "ms02"
    When client A joins
    And every peer takes a screenshot named "ms02-birth"
    And every peer opens the starmap
    And every peer takes a screenshot named "ms02-starmap"
    And every peer shuts the starmap
    Then every peer generated the same TitanWorlds galaxy
    And all peers agree
    And no peer logged an error

  # The lobby path: the host's TitanWorlds panel starts the game from inside Nebula's lobby.
  Scenario: MS03 a client joins a TitanWorlds game started in the multiplayer lobby
    Given the host starts a TitanWorlds game from the profile "central-binary" with Dark Fog in the multiplayer lobby
    Then the lobby start of TitanWorlds succeeded
    And the host generated a TitanWorlds galaxy
    When client A joins
    And every peer takes a screenshot named "ms03-birth"
    Then every peer generated the same TitanWorlds galaxy
    And all peers agree
    And no peer logged an error

  # Wide system, Dark Fog on: both peers hold a sphere and hives for every sun. Real ejector and silo ticks on a planet the
  # client never loads reach it as launches (rockets and sails to sun 1); an ejector orbit and a silo target changed after
  # the join, through each peer's window or button, reach the other.
  Scenario: MS04 a client sees the spheres, hives, launches, ejector orbits and silo targets of every sun
    Given the host plays a new TitanWorlds game from the profile "wide-binary" with Dark Fog
    And the host rigs a sphere with sails for every sun of the birth system
    And the host switches the test power on
    And the host builds an ejector 6 m east, loaded
    And the host builds a silo 12 m east, loaded
    And the host sets the ejector to sun 1 orbit 1
    And the host sets the silo to sun 1 orbit 0
    And host is at another planet
    And the host builds an ejector 6 m east, loaded
    And the host builds a silo 12 m east, loaded
    And the host sets the ejector to sun 1 orbit 1
    And the host sets the silo to sun 1 orbit 0
    And the host saves the game as "ms04"
    And the host hosts the saved game "ms04"
    And the host keeps launching sails from another planet to sun 1 orbit 1
    When client A joins
    And the peers wait 5 seconds
    And every peer reports its suns as "arrived"
    And the host stops launching sails
    Then the host's sails to sun 1 from before the join end within 1 unit of client A's in the report "arrived"
    When the peers wait 10 seconds
    And every peer reports its suns as "joined"
    And every peer takes a screenshot named "ms04-joined"
    Then every peer's report "joined" has 2 suns with a sphere each and hives on some
    And the peers' reports "joined" agree on spheres, hives, silos and ejectors
    And every peer's report "joined" has its suns within 200 units of the kinematics at its tick
    # The host's own planet is not loaded by the client: its silo and ejector reach the client through Nebula's launches.
    When the peers wait 20 seconds
    And every peer reports its suns as "fired"
    Then the report "fired" of host shows rockets in flight to sun 1
    And the report "fired" of client A shows rockets in flight to sun 1
    When host launches 3 sails from another planet to sun 1 orbit 1
    And host launches 3 sails to an ordinary star's sphere
    And the peers wait 8 seconds
    And every peer reports its suns as "flying"
    Then the report "flying" of host shows sail bullets in flight to sun 1 ending on its orbit
    And the report "flying" of client A shows sail bullets in flight to sun 1 ending on its orbit
    And the report "flying" of client A has at least 3 sails to sun 1 that "fired" has not
    And the ordinary star's sail bullets in the report "flying" of host end on its orbit
    # After the join, on the home planet both peers loaded.
    Given host is at the home planet
    And client A sets the ejector to sun 0 orbit 2
    And the host sets the silo to sun 0 orbit 0
    And the peers wait 3 seconds
    And client A sets the silo to sun 1 orbit 0
    Then the report "after" of host has a line starting "ejector 103 1 code=2"
    And the report "after" of host has a line starting "silo 103 1 slot=1"
    When the host sets the ejector to sun 1 orbit 2
    And the host sets the silo to sun 0 orbit 0
    Then the report "after2" of client A has a line starting "ejector 103 1 code=34"
    And the report "after2" of client A has no line starting "silo 103 1"
    And no peer logged an error

  # Three suns with Dark Fog of density 3: the host designs a sphere for every sun and builds loaded ejectors and silos; every
  # peer ends up with the same spheres and hives at every sun.
  Scenario: MS05 a client sees the spheres, launchers and hives of a three-sun system
    Given the host plays a new TitanWorlds game from the profile "triple-wide" with Dark Fog of density 3
    And the host switches the test power on
    And the host designs the sphere of every sun of the birth system
    And the host builds a loaded ejector and silo for every sun
    And the host saves the game as "ms05"
    And the host hosts the saved game "ms05"
    When client A joins
    And client A holds the host's sphere of every sun
    And the peers wait 20 seconds
    And every peer reports its suns as "end"
    And every peer opens the starmap
    And the peers wait 4 seconds
    And every peer takes a screenshot named "ms05-starmap"
    And every peer shuts the starmap
    Then every peer's spheres have the same shape
    And every peer's report "end" has hives at every sun
    And all peers agree
    And no peer logged an error

  # The long one: ten minutes of launches to four suns, one a neutron star and one a black hole, with hives at every sun. Then the
  # client leaves, the host saves and hosts that save, and the client comes back.
  Scenario: MS06 a four-sun game runs on, is saved and hosted again
    Given the host plays a new TitanWorlds game from the profile "quad-wide" with Dark Fog of density 3
    And the host switches the test power on
    And the host designs the sphere of every sun of the birth system
    And the host builds a loaded ejector and silo for every sun
    And the host saves the game as "ms06"
    And the host hosts the saved game "ms06"
    When client A joins
    And client A holds the host's sphere of every sun
    And the peers wait 600 seconds
    And every peer reports its suns as "long"
    And every peer takes a screenshot named "ms06-long"
    Then every peer's report "long" has 4 suns with a sphere each and hives on some
    And every peer's report "long" has hives at every sun
    And every peer's report "long" has its suns within 200 units of the kinematics at its tick
    And the peers' reports "long" agree on spheres, hives, silos and ejectors
    And every peer's spheres have the same shape
    When client A leaves
    Given the host saves the game as "ms06-later"
    And the host hosts the saved game "ms06-later"
    When client A rejoins
    And client A holds the host's sphere of every sun
    And the peers wait 30 seconds
    And every peer reports its suns as "again"
    And every peer takes a screenshot named "ms06-again"
    Then every peer's report "again" has 4 suns with a sphere each and hives on some
    And every peer's report "again" has its suns within 200 units of the kinematics at its tick
    And the peers' reports "again" agree on spheres, hives, silos and ejectors
    And every peer's spheres have the same shape
    And all peers agree
    And no peer logged an error
