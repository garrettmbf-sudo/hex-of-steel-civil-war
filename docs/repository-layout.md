# Repository layout and migration

The public conversion repo serves as the index and canonical catalog of shared art. Each native battle's main repo owns its scenario files, source, install guide and packaged builds. Its review branches may contain newer experiments that are not part of the release. Atlanta is excluded from this migration.

| Line | Pinned starting point |
| --- | --- |
| Chickamauga source | [Registered Ground + command rally](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/bb34aee2655990da8e2a04130d377ee855cbf0f3) |
| Chickamauga reproducible release | [0.9.1](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/efe3ce944be438d237602e3341c8acbe6a5da3b3) |
| Vicksburg stable import | [Native 0.11 tree](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/1b156cdcee3d59c0f0ce0276152f82118beff284/vicksburg) |
| Kernstown existing separate repository | [Refit 0.4.3](https://github.com/garrettmbf-sudo/hex-of-steel-first-kernstown/tree/4e88039286b096d9b8b9f26dc9eadd850e4d92a9) |

No source branches, issues, PRs or downloads are deleted. Published Git commit links remain valid. Chickamauga's staging tree is not a new repository. When a dedicated repository is available, copy the staging tree after a rights review and compare its source and build hashes before pointing the index there. Standalone release archives should be independently installable even if the same portrait source was used by multiple battles.
