using System;
using System.ComponentModel;

namespace FolderSynchronizer
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Welcome to Folder Synchronizer!");
            Console.WriteLine("Please provide the required paths.");
            Console.WriteLine("-----------------------------------");
            
            Console.WriteLine("Enter the path for the source folder");
            
            String source = Console.ReadLine();

            while (!Directory.Exists(source))
            {
                Console.WriteLine("This path does not exist. Enter a proper path.");
                source = Console.ReadLine();
            }
           
            Console.WriteLine("Enter the path for the copy folder");
            String copy = Console.ReadLine();
            while (!Directory.Exists(copy))
            {
                Console.WriteLine("This path does not exist. Enter a proper path.");
                copy = Console.ReadLine();
            }
            
            Console.WriteLine("Enter the path for the log file (must be in .txt format):");
            String log = Console.ReadLine();
            while (true)
            {
                if (Path.GetExtension(log).ToLower() != ".txt")
                {
                    Console.WriteLine("Invalid file format. Please enter a path to a .txt file.");
                    log = Console.ReadLine();
                    continue; 
                }
                
                string logDirectory = Path.GetDirectoryName(log);
                if (!string.IsNullOrEmpty(logDirectory) && !Directory.Exists(logDirectory))
                {
                    Console.WriteLine($"The directory '{logDirectory}' does not exist. Please enter a proper path.");
                    log = Console.ReadLine();
                    continue; // Go to the next loop iteration
                }

                break;
            }
            
            Console.WriteLine("Enter the interval between synchronizations in minutes.");
            int intervalMinutes;
            while (!int.TryParse(Console.ReadLine(), out intervalMinutes))
            {
                Console.WriteLine("Invalid input. Please enter a proper number.");
            }
            DateTime lastSynchro = DateTime.MinValue; //I want the initial synchro to happen right after I run the programme
            DateTime currentSynchro = DateTime.Now;
            TimeSpan interval = TimeSpan.FromMinutes(intervalMinutes);
            while (true)
            {
                currentSynchro = DateTime.Now;
                lastSynchro = SynchronizeFolders(source, copy, interval, log, lastSynchro);      
                await Task.Delay(60_000); 
            }

        }

        static DateTime SynchronizeFolders(String sourceFolder, String copyFolder, 
            TimeSpan interval, String logFile,  DateTime lastSynchro)
        {
            if (DateTime.Now - lastSynchro < interval)
            {
                return lastSynchro;
            }
            DateTime startSynchro = DateTime.Now;
           
            //first im creating/copying folders/files
            RecursiveFolderSource(sourceFolder, copyFolder, logFile, lastSynchro);
            
            //then im removing ones that are no longer in source folder
            RecursiveFolderCopy(sourceFolder, copyFolder, logFile);
            
            return startSynchro;
        }

        static void RecursiveFolderSource(String sourceFolder, String copyFolder, String logFile, DateTime lastSynchro)
        {
            DirectoryInfo source = new DirectoryInfo(sourceFolder);
            if (Directory.Exists(sourceFolder))
            {
                foreach (FileSystemInfo f in source.GetFileSystemInfos())
                {
                    try
                    {
                        if (f is FileInfo)
                        {
                            DateTime lastModified;
                            
                            lastModified = File.GetLastWriteTime(f.FullName);
                            if (lastModified > lastSynchro)
                            {
                                String destinationPath = Path.Combine(copyFolder, f.Name);
                                bool doesItExist = File.Exists(destinationPath);
                                File.Copy(f.FullName, destinationPath, true);

                                String log = doesItExist
                                    ? "File " + f.Name + " edited at " + DateTime.Now
                                    : "File " + f.Name + " created at " + DateTime.Now;
                                using (StreamWriter sw = new StreamWriter(Path.GetFullPath(logFile), append: true))
                                {
                                    sw.WriteLine(log);
                                }
                                
                                Console.WriteLine(log);
                            }
                                
                            
                        }
                        else if (f is DirectoryInfo dir) 
                        {
                            if (dir.CreationTime > lastSynchro)
                            {
                                String newFolderPath = Path.Combine(copyFolder, dir.Name);
                                Directory.CreateDirectory(newFolderPath);
                                String log = "New folder " + dir.Name + " created at " + DateTime.Now;
                                using (StreamWriter sw = new StreamWriter(Path.GetFullPath(logFile), append: true))
                                {
                                    sw.WriteLine(log);
                                }

                                ;
                                Console.WriteLine(log);
                            }

                            String targetFolder = Path.Combine(copyFolder, dir.Name);
                            RecursiveFolderSource(dir.FullName, targetFolder, logFile, lastSynchro);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing {f.FullName}: {ex.Message}");

                    }
                }
            }
        }

        static void RecursiveFolderCopy(String sourceFolder, String copyFolder, String logFile)
     
        {
            DirectoryInfo copyDir = new DirectoryInfo(copyFolder);
            if (Directory.Exists(copyFolder))
            {
                
                foreach (FileSystemInfo f in copyDir.GetFileSystemInfos())
                {
                    try
                    {

                        if (f is FileInfo) 
                        {
                            String
                                sourceFilePath =
                                    Path.Combine(sourceFolder,
                                        f.Name); //creating a path from the source folder for the file currently being checked (to see if it exists in source)
                            if (!File.Exists(sourceFilePath))
                            {
                                File.Delete(f.FullName);
                                String log = "File " + f.Name + " deleted at " + DateTime.Now;
                                using (StreamWriter sw = new StreamWriter(Path.GetFullPath(logFile), append: true))
                                {
                                    sw.WriteLine(log);
                                }
                                
                                Console.WriteLine(log);
                            }
                            
                        }
                        else if (f is DirectoryInfo dir) 
                        {
                            String
                                sourceFilePath =
                                    Path.Combine(sourceFolder,
                                        dir.Name); 
                            if (!Directory.Exists(sourceFilePath))
                            {
                                Directory.Delete(f.FullName, true); //delete everything in the folder too
                                String log = "Folder " + dir.Name + " deleted at " + DateTime.Now;
                                using (StreamWriter sw = new StreamWriter(Path.GetFullPath(logFile), append: true))
                                {
                                    sw.WriteLine(log);
                                }

                                Console.WriteLine(log);
                            }
                            else
                            {
                                RecursiveFolderCopy(sourceFilePath, dir.FullName, logFile);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing {f.FullName}: {ex.Message}");
                        if (ex is UnauthorizedAccessException)
                        {
                            Console.WriteLine("Possible reason: Access to the folder is denied. Check your permissions or if another program is using the folder.");
                        }
                        else if (ex is IOException)
                        {
                            Console.WriteLine("Possible reason: The folder or a file inside is currently in use by another process.");
                        }

                        using (StreamWriter sw = new StreamWriter(Path.GetFullPath(logFile), append: true))
                        {
                            sw.WriteLine($"Error at {DateTime.Now}: {ex.Message} while processing {f.FullName}");
                        }
                    }
                }
            }
        }
    }
}